# Verification record

## Review of commit 1874f0e

The local main branch was clean and tracked origin/main. The GitHub URL configured for origin is https://github.com/shennawy1/SCM-4272. The command-line remote lookup failed on DNS, but the GitHub browser showed main at 1874f0e and the repository marked Public. The assignment requires Private and course-team access. Visibility and access have not been changed.

## Assignment coverage

| Task | Source review | Evidence still needed |
|---|---|---|
| 1 REST | Seed data matches assignment-config.json. Booking implements CRUD, validation and the three-seat limit. TicketCapacity exposes resource reads. Development OpenAPI is mapped. | Capture request/response examples and verify Swagger examples. |
| 2 gRPC | Proto3 contract, server, typed client, reservation and release logic and integration client are present. | Save the successful Jenkins test output and verify failure handling with the services running. |
| 3 SOAP | SOAP 1.1 endpoint calls gRPC and raises a fault for invalid IDs. WSDL is configured through SoapCore. | Save a working client request and valid/fault responses. |
| 4 WebSocket | Authenticated endpoint accepts a resource ID in the query and sends a JSON acknowledgement and booking events. | Capture events on one open connection. Subscription currently uses a query parameter; the assignment also requests JSON subscription. |
| 5 JWT | Signature, lifetime, issuer and audience validation are configured. PUT and DELETE require Admin. | Capture missing/invalid token 401 and User role 403 results. Token issuance is for local demonstrations only. |
| 6 Deployment | Two Dockerfiles, tagged images, Deployments, Services, secret references and Jenkins stages are present. | Save Jenkins SUCCESS console, pods.txt, services.txt and rollout evidence. |
| 7 Testing | Executable gRPC integration client is present. | Provide executable tests and results for the remaining scenarios and perform the requested individual change during demonstration. |

## Checks performed during review

- Compared the manifest namespace, image tags, ports and secret references with the Jenkinsfile and application configuration.
- Scanned tracked files and Git patches across all local refs for common private-key, GitHub-token, AWS-key, JWT and literal credential patterns. No matches were found. This pattern scan cannot rule out every possible secret.
- Kubernetes context reported kind-scm-4272, but the API server was unreachable. No live cluster changes were made.
- A local build attempt in the review environment failed with an MSBuild server connection error. Jenkins build #12 was reviewed in the browser and finished SUCCESS. The console excerpt and transcribed archived listings are included here. The full console is linked in the excerpt.
- The pipeline archives pods.txt and services.txt. Download those and the actual successful console log from the Jenkins build. Review and remove tokens or other sensitive values before committing.

## Submission

Add labelled, genuine execution results here after running the demonstrations. Ensure the private GitHub repository grants the course team access. Submit the GitHub profile URL as specified in the assignment. Confirm the final commit is visible on GitHub.
