pipeline {
    agent any

    options {
        timestamps()
        disableConcurrentBuilds()
        timeout(time: 30, unit: 'MINUTES')
    }

    environment {
        K8S_NAMESPACE = 'scm-4272'
        KIND_CLUSTER = 'scm-4272'
        TICKET_IMAGE = 'ticket-capacity-4272:v1.0'
        BOOKING_IMAGE = 'booking-4272:v1.0'
    }

    stages {

        stage('Configure Tool Paths') {
            steps {
                script {
                    env.PATH = "C:\\Users\\elshennawy\\AppData\\Local\\Programs\\DockerDesktop\\resources\\bin;" +
                               "C:\\Users\\elshennawy\\AppData\\Local\\Microsoft\\WinGet\\Packages\\Kubernetes.kind_Microsoft.Winget.Source_8wekyb3d8bbwe;" +
                               "C:\\Program Files\\Git\\cmd;" +
                               env.PATH
                }
            }
        }

        stage('Restore and Build') {
            steps {
                bat 'dotnet restore SCM-4272.slnx'
                bat 'dotnet build SCM-4272.slnx --no-restore -c Release'
            }
        }

        stage('Verify Kubernetes Access') {
            steps {
                bat 'kubectl get nodes'
                bat 'kubectl get pods -n %K8S_NAMESPACE%'
            }
        }

        stage('gRPC Integration Test') {
            steps {
                powershell '''
                    $process = Start-Process kubectl `
                        -ArgumentList "port-forward service/ticket-capacity 5058:5058 -n scm-4272" `
                        -PassThru `
                        -WindowStyle Hidden

                    try {
                        Start-Sleep -Seconds 5

                        if ($process.HasExited) {
                            throw "kubectl port-forward stopped unexpectedly."
                        }

                        dotnet run --project tests/TicketCapacity.GrpcTest -c Release --no-build

                        if ($LASTEXITCODE -ne 0) {
                            throw "gRPC integration tests failed."
                        }
                    }
                    finally {
                        if (!$process.HasExited) {
                            Stop-Process -Id $process.Id -Force
                        }

                        kubectl rollout restart deployment/ticket-capacity -n scm-4272
                        kubectl rollout status deployment/ticket-capacity -n scm-4272
                    }
                '''
            }
        }

        stage('Build Docker Images') {
            steps {
                bat 'docker build -f src/TicketCapacity/Dockerfile -t %TICKET_IMAGE% .'
                bat 'docker build -f src/Booking/Dockerfile -t %BOOKING_IMAGE% .'
            }
        }

        stage('Load Images into Kind') {
            steps {
                bat 'kind load docker-image %TICKET_IMAGE% --name %KIND_CLUSTER%'
                bat 'kind load docker-image %BOOKING_IMAGE% --name %KIND_CLUSTER%'
            }
        }

        stage('Deploy to Kubernetes') {
            steps {
                bat 'kubectl apply -f deployment/k8s.yaml'
                bat 'kubectl rollout status deployment/ticket-capacity -n %K8S_NAMESPACE%'
                bat 'kubectl rollout status deployment/booking -n %K8S_NAMESPACE%'
            }
        }

        stage('Verify Deployment') {
            steps {
                bat 'if not exist artifacts mkdir artifacts'
                bat 'kubectl get pods,services -n %K8S_NAMESPACE% > artifacts\\cluster-status.txt 2>&1'
                bat 'kubectl get deployments -n %K8S_NAMESPACE%'
            }
        }
    }

    post {
        always {
            archiveArtifacts artifacts: 'artifacts/**', allowEmptyArchive: true
        }

        success {
            echo 'SCM-4272 pipeline completed successfully.'
        }

        failure {
            echo 'SCM-4272 pipeline failed. Check the console output.'
        }
    }
}