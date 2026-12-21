```groovy
        stage('Diagnose Kubernetes Environment') {
            steps {
                bat '''
                    echo === JENKINS USER ===
                    whoami

                    echo === USER PROFILE ===
                    echo %USERPROFILE%

                    echo === KUBECONFIG ===
                    echo %KUBECONFIG%

                    echo === PROXY SETTINGS ===
                    set | findstr /I "PROXY"

                    echo === KUBERNETES CONTEXT ===
                    kubectl config current-context

                    echo === KUBERNETES API SERVER ===
                    kubectl config view --minify -o jsonpath="{.clusters[0].cluster.server}"
                    echo.
                '''
            }
        }
```