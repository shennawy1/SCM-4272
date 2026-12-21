# SCM-4272 — Events Booking System

Assignment number 4272. The Events project uses Booking (transactions) and TicketCapacity (availability). A booking can contain 1–3 seats. The initial resources are 4272-R1 (4292 seats), 4272-R2 (4297), and 4272-R3 (4302). The Kubernetes namespace is scm-4272.

## Architecture

Booking exposes authenticated REST CRUD, SOAP 1.1 availability through gRPC, and WebSocket notifications. TicketCapacity owns in-memory resource and reservation state and exposes REST and gRPC. Both services use one replica in Kubernetes. Restarting the pods resets their in-memory state and discards bookings and reservations. Restart both deployments together when resetting a demonstration.

| Service | Local address | Interface |
|---|---|---|
| Booking | http://localhost:5055 | REST, SOAP, WebSocket |
| TicketCapacity | http://localhost:5057 | REST |
| TicketCapacity | http://localhost:5058 | gRPC over HTTP/2 (h2c) |

## Prerequisites and setup

Use .NET SDK 11, Docker with Linux containers, kind, kubectl, Git and Jenkins for the pipeline. The projects target net11.0 and pin NuGet package versions in their project files. Dockerfiles use the .NET 11 SDK and ASP.NET runtime images. The Jenkinsfile currently contains Windows-specific tool paths and a kubeconfig path; adapt these to the Jenkins agent before running it elsewhere.

From the repository root, configure a local signing key using .NET user secrets. Generate a fresh key and keep it outside Git.

```powershell
$key = [Convert]::ToBase64String([System.Security.Cryptography.RandomNumberGenerator]::GetBytes(64))
dotnet user-secrets set "Jwt:Key" $key --project src/Booking
dotnet user-secrets set "Jwt:Issuer" "SCM-4272" --project src/Booking
dotnet user-secrets set "Jwt:Audience" "SCM-4272-Booking-Clients" --project src/Booking
dotnet user-secrets set "Jwt:ExpiryMinutes" "60" --project src/Booking
dotnet restore SCM-4272.slnx
dotnet build SCM-4272.slnx -c Release --no-restore
```

Start TicketCapacity and Booking in separate terminals.

```powershell
dotnet run --project src/TicketCapacity
dotnet run --project src/Booking
```

Development OpenAPI documents are at /openapi/v1.json on each service. SOAP WSDL is at http://localhost:5055/BookingService.asmx?wsdl. SOAP and gRPC are intended for internal access. Use HTTP and WebSockets only in an isolated local development environment.

## API examples

Generate a local demonstration token. The token endpoint accepts a requested role for demonstration purposes and is not a production identity provider. Never commit tokens or keys.

```powershell
$token = (Invoke-RestMethod http://localhost:5055/api/auth/token -Method Post -ContentType 'application/json' -Body '{"username":"demo","role":"Admin"}').accessToken
$headers = @{Authorization="Bearer $token"}
$booking = Invoke-RestMethod http://localhost:5055/api/bookings -Method Post -Headers $headers -ContentType 'application/json' -Body '{"resourceId":"4272-R1","seats":2}'
Invoke-RestMethod http://localhost:5055/api/bookings -Headers $headers
Invoke-RestMethod "http://localhost:5055/api/bookings/$($booking.id)" -Headers $headers
Invoke-RestMethod "http://localhost:5055/api/bookings/$($booking.id)" -Method Put -Headers $headers -ContentType 'application/json' -Body '{"resourceId":"4272-R1","seats":3}'
Invoke-RestMethod "http://localhost:5055/api/bookings/$($booking.id)" -Method Delete -Headers $headers
Invoke-RestMethod http://localhost:5057/api/resources
```

Booking reads and creation require a signed JWT. Updates and cancellation require the Admin role. A WebSocket client connects to /ws/bookings with resourceId and access_token query parameters and receives a subscription acknowledgement and JSON events. Avoid recording URLs containing tokens. The gRPC contract is in src/TicketCapacity/Protos/ticket_capacity.proto.

## Local Kubernetes deployment

Create a kind cluster named scm-4272 if it does not already exist. Use an isolated cluster and the intended kubectl context. Create the namespace and supply the signing secret at runtime. Keep the key consistent with any local Booking instance.

```powershell
kind create cluster --name scm-4272
kubectl create namespace scm-4272
kubectl -n scm-4272 create secret generic booking-jwt-secret --from-literal="Jwt__Key=$key" --from-literal="Jwt__Issuer=SCM-4272" --from-literal="Jwt__Audience=SCM-4272-Booking-Clients" --from-literal="Jwt__ExpiryMinutes=60"
docker build -f src/TicketCapacity/Dockerfile -t ticket-capacity-4272:v1.0 .
docker build -f src/Booking/Dockerfile -t booking-4272:v1.0 .
kind load docker-image ticket-capacity-4272:v1.0 --name scm-4272
kind load docker-image booking-4272:v1.0 --name scm-4272
kubectl apply -f deployment/k8s.yaml
kubectl rollout status deployment/ticket-capacity -n scm-4272
kubectl rollout status deployment/booking -n scm-4272
kubectl get pods,services -n scm-4272
```

For local access, run each port-forward in a separate terminal.

```powershell
kubectl -n scm-4272 port-forward service/booking 5055:5055
kubectl -n scm-4272 port-forward service/ticket-capacity 5057:5057 5058:5058
```

## Testing and pipeline

With TicketCapacity running on port 5058 and a fresh resource store, run the integration client.

```powershell
dotnet run --project tests/TicketCapacity.GrpcTest -c Release
```

The gRPC test reserves capacity on R1 and leaves 2 seats at the end. Restart TicketCapacity before using it again. The Jenkinsfile builds the solution, verifies cluster access, runs the gRPC test against a port-forwarded service, restarts TicketCapacity to reset its state, builds and loads both images, deploys the manifests, and archives pod and service listings. The pipeline requires an existing cluster and a running TicketCapacity deployment for its test stage. Its restart resets in-memory state, so use a dedicated assignment cluster.

## Evidence and sources

See evidence/ for labelled verification records. Capture the successful Jenkins console and its pods.txt and services.txt artifacts from the actual build. Demonstrate REST, SOAP success and fault, WebSocket events, JWT rejection and role restrictions, and the individual change requested during the demonstration. Do not include signing keys or bearer tokens in evidence.

The implementation uses ASP.NET Core, gRPC for .NET, Google Protobuf and SoapCore. Package versions are recorded in the project files. The SOAP endpoint is implemented with SoapCore. No external source code is included here beyond the referenced packages.

### API demonstration scripts

With both services running in an isolated local environment, use PowerShell 7 to run the following checks. The API script creates and cancels its own booking and checks the WebSocket events on one connection. The SOAP script discovers the request from the live WSDL. These scripts require running services.

~~~powershell
pwsh -File scripts/verify-api.ps1
pwsh -File scripts/verify-soap.ps1
~~~

Save the actual console results in evidence/ after a successful run. These checks have not been run against the live services during the documentation review.
