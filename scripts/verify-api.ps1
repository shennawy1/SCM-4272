param(
    [string]$BookingUrl = 'http://localhost:5055',
    [string]$CapacityUrl = 'http://localhost:5057'
)
$ErrorActionPreference = 'Stop'
function Assert-Status($Status, $Expected, $Label) {
    if ($Status -ne $Expected) { throw "$Label returned $Status; expected $Expected" }
    Write-Output "PASS $Label ($Status)"
}
function Invoke-TestRequest($Url, $Method = 'GET', $Headers = @{}, $Body = $null) {
    $arguments = @{ Uri = $Url; Method = $Method; Headers = $Headers; SkipHttpErrorCheck = $true }
    if ($null -ne $Body) {
        $arguments.ContentType = 'application/json'
        $arguments.Body = ConvertTo-Json -InputObject $Body -Compress
    }
    Invoke-WebRequest @arguments
}
function Receive-TestMessage($Socket) {
    $buffer = [byte[]]::new(8192)
    $result = $Socket.ReceiveAsync([ArraySegment[byte]]::new($buffer), [Threading.CancellationToken]::None).GetAwaiter().GetResult()
    if (!$result.EndOfMessage) { throw 'Unexpected fragmented message' }
    [Text.Encoding]::UTF8.GetString($buffer, 0, $result.Count) | ConvertFrom-Json
}
# Run against an isolated local instance. This creates and cancels its own booking.
$admin = (Invoke-RestMethod "$BookingUrl/api/auth/token" -Method Post -ContentType 'application/json' -Body '{"username":"demo-admin","role":"Admin"}').accessToken
$user = (Invoke-RestMethod "$BookingUrl/api/auth/token" -Method Post -ContentType 'application/json' -Body '{"username":"demo-user","role":"User"}').accessToken
$ah = @{ Authorization = "Bearer $admin" }
$uh = @{ Authorization = "Bearer $user" }
$payload = @{ resourceId = '4272-R1'; seats = 2 }
Assert-Status (Invoke-TestRequest "$BookingUrl/api/bookings").StatusCode 401 'missing token'
Assert-Status (Invoke-TestRequest "$BookingUrl/api/bookings" GET @{Authorization='Bearer invalid'}).StatusCode 401 'invalid token'
Assert-Status (Invoke-TestRequest "$CapacityUrl/api/resources").StatusCode 200 'resource list'
Assert-Status (Invoke-TestRequest "$BookingUrl/api/bookings" GET $ah).StatusCode 200 'authorized list'
$before = (Invoke-RestMethod "$CapacityUrl/api/resources/4272-R1").availableSeats
Assert-Status (Invoke-TestRequest "$BookingUrl/api/bookings" POST $ah @{resourceId='4272-R1';seats=4}).StatusCode 400 'seat limit'
Assert-Status (Invoke-TestRequest "$BookingUrl/api/bookings" POST $ah @{resourceId='invalid';seats=1}).StatusCode 400 'invalid resource'
if ((Invoke-RestMethod "$CapacityUrl/api/resources/4272-R1").availableSeats -ne $before) { throw 'Rejected requests changed capacity' }
$ws = [Net.WebSockets.ClientWebSocket]::new()
$uri = [Uri](($BookingUrl -replace '^http','ws') + "/ws/bookings?resourceId=4272-R1&access_token=$admin")
$id = $null
try {
    $ws.ConnectAsync($uri, [Threading.CancellationToken]::None).GetAwaiter().GetResult()
    if ((Receive-TestMessage $ws).type -ne 'subscription_ack') { throw 'Missing subscription acknowledgement' }
    Write-Output 'PASS WebSocket acknowledgement'
    $created = Invoke-RestMethod "$BookingUrl/api/bookings" -Method Post -Headers $ah -ContentType 'application/json' -Body (ConvertTo-Json $payload)
    $id = $created.id
    Write-Output 'PASS booking creation'
    if ((Receive-TestMessage $ws).eventType -ne 'created') { throw 'Missing created event' }
    Assert-Status (Invoke-TestRequest "$BookingUrl/api/bookings/$id" GET $ah).StatusCode 200 'get booking'
    Assert-Status (Invoke-TestRequest "$BookingUrl/api/bookings/$id" PUT $uh $payload).StatusCode 403 'user update forbidden'
    Assert-Status (Invoke-TestRequest "$BookingUrl/api/bookings/$id" DELETE $uh).StatusCode 403 'user delete forbidden'
    Assert-Status (Invoke-TestRequest "$BookingUrl/api/bookings/$id" PUT $ah @{resourceId='4272-R1';seats=3}).StatusCode 200 'admin update'
    if ((Receive-TestMessage $ws).eventType -ne 'updated') { throw 'Missing updated event' }
    Assert-Status (Invoke-TestRequest "$BookingUrl/api/bookings/$id" DELETE $ah).StatusCode 200 'admin cancel'
    $id = $null
    if ((Receive-TestMessage $ws).eventType -ne 'cancelled') { throw 'Missing cancelled event' }
    if ((Invoke-RestMethod "$CapacityUrl/api/resources/4272-R1").availableSeats -ne $before) { throw 'Capacity was not restored' }
    Write-Output 'PASS WebSocket events and capacity restored'
}
finally {
    if ($id) { Invoke-WebRequest "$BookingUrl/api/bookings/$id" -Method Delete -Headers $ah -SkipHttpErrorCheck | Out-Null }
    $ws.Dispose()
}
