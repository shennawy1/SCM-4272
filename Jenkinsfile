pipeline {
    agent any

    environment {
        K8S_NAMESPACE = 'scm-4272'
        KIND_CLUSTER  = 'scm-4272'
    }

    stages {
        stage('Restore & Build') {
            steps {
                bat 'dotnet restore'
                bat 'dotnet build --no-restore -c Release'
            }
        }

        stage('Build Docker Images') {
            steps {
                bat 'docker build -f src/TicketCapacity/Dockerfile -t ticket-capacity:latest .'
                bat 'docker build -f src/Booking/Dockerfile -t booking:latest .'
            }
        }

        stage('Load Images into Kind') {
            steps {
                bat 'kind load docker-image ticket-capacity:latest --name %KIND_CLUSTER%'
                bat 'kind load docker-image booking:latest --name %KIND_CLUSTER%'
            }
        }

        stage('Deploy to Kubernetes') {
            steps {
                bat 'kubectl apply -f deployment/k8s.yaml'
                bat 'kubectl rollout status deployment/ticket-capacity -n %K8S_NAMESPACE%'
                bat 'kubectl rollout status deployment/booking -n %K8S_NAMESPACE%'
            }
        }

        stage('Verify Cluster Status') {
            steps {
                bat 'kubectl get pods,svc -n %K8S_NAMESPACE%'
            }
        }
    }
}