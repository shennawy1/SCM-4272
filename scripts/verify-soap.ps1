param([string]$BookingUrl = 'http://localhost:5055')
$ErrorActionPreference = 'Stop'

# Discover the request element and SOAP action from the running WSDL.
[xml]$wsdl = (Invoke-WebRequest "$BookingUrl/BookingService.asmx?wsdl").Content
$operation = $wsdl.SelectSingleNode("//*[local-name()='binding']/*[local-name()='operation'][contains(@name,'GetResourceAvailability')]")
if (!$operation) { throw 'Availability operation missing from WSDL binding' }
$name = $operation.GetAttribute('name')
$actionNode = $operation.SelectSingleNode("./*[local-name()='operation']")
$action = $actionNode.GetAttribute('soapAction')
$contract = $wsdl.SelectSingleNode("//*[local-name()='portType']/*[local-name()='operation'][@name='$name']/*[local-name()='input']")
$messageName = ($contract.GetAttribute('message') -split ':')[-1]
$part = $wsdl.SelectSingleNode("//*[local-name()='message'][@name='$messageName']/*[local-name()='part']")
$element = $part.GetAttribute('element')
$pieces = $element -split ':'
$elementName = $pieces[-1]
$prefix = if ($pieces.Count -gt 1) { $pieces[0] } else { '' }
$elementNamespace = $part.GetNamespaceOfPrefix($prefix)
if (!$action -or !$elementNamespace) { throw 'Could not resolve SOAP request from WSDL' }

function Invoke-Availability($ResourceId) {
    $escaped = [Security.SecurityElement]::Escape($ResourceId)
    $xml = "<s:Envelope xmlns:s='http://schemas.xmlsoap.org/soap/envelope/'><s:Body><$elementName xmlns='$elementNamespace'><resourceId>$escaped</resourceId></$elementName></s:Body></s:Envelope>"
    Invoke-WebRequest "$BookingUrl/BookingService.asmx" -Method Post -ContentType 'text/xml; charset=utf-8' -Headers @{ SOAPAction = ('"' + $action + '"') } -Body $xml -SkipHttpErrorCheck
}
$valid = Invoke-Availability '4272-R1'
if ($valid.StatusCode -ne 200 -or $valid.Content -notmatch '4272-R1') { throw 'Valid SOAP request failed' }
Write-Output "PASS valid SOAP response ($($valid.StatusCode))"
$invalid = Invoke-Availability 'invalid'
if ($invalid.Content -notmatch 'Fault') { throw 'Expected a SOAP fault for invalid resource' }
Write-Output "PASS invalid resource SOAP fault ($($invalid.StatusCode))"
