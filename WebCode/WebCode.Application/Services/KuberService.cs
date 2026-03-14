using k8s;
using k8s.Models;
using WebCode.Application.Abstractions;
using WebCode.Application.DTO;
using WebCode.Application.Enums;

namespace WebCode.Application.Services
{
    public class KuberService : IKuberService
    {
        private readonly IKubernetes _k8s;
        public KuberService(KubernetesClientConfiguration config)
        {
            _k8s = new Kubernetes(config);
            Console.WriteLine("KuberService initialized.");
        }

        public async Task<string> RunPodAsync(RunRequest runRequest, CancellationToken cancellationToken)
        {
            var podName = $"pod-{runRequest.Language.ToString().ToLower()}-{Guid.NewGuid():N}";
            Console.WriteLine($"[INFO] Generating pod with name: {podName}");

            var (image, command) = GetContainerSpec(runRequest.Language, runRequest.Code);
            Console.WriteLine($"[INFO] Using container image: {image}");
            Console.WriteLine($"[INFO] Command to run: {string.Join(" ", command)}");

            var pod = new V1Pod
            {
                Metadata = new V1ObjectMeta { Name = podName },
                Spec = new V1PodSpec
                {
                    RestartPolicy = "Never",
                    Containers = new List<V1Container>
                    {
                        new V1Container
                        {
                            Name = "executor",
                            Image = image,
                            Command = command
                        }
                    }
                }
            };

            Console.WriteLine("[INFO] Creating pod in Kubernetes...");
            await _k8s.CoreV1.CreateNamespacedPodAsync(pod, "default", cancellationToken: cancellationToken);
            Console.WriteLine("[INFO] Pod created successfully.");

            Console.WriteLine("[INFO] Waiting for pod to be ready...");
            await WaitForPodReady(podName, cancellationToken);
            Console.WriteLine("[INFO] Pod is ready.");

            Console.WriteLine("[INFO] Reading pod logs...");
            var logs = await _k8s.CoreV1.ReadNamespacedPodLogAsync(podName, "default", "executor", cancellationToken: cancellationToken);

            using var reader = new StreamReader(logs);
            var result = await reader.ReadToEndAsync();
            Console.WriteLine("[INFO] Pod logs read successfully.");

            await _k8s.CoreV1.DeleteNamespacedPodAsync(podName, "default", cancellationToken: cancellationToken);
            Console.WriteLine("[INFO] Pod deleted.");

            Console.WriteLine("[INFO] Execution result:");
            Console.WriteLine(result);

            return result;
        }

        private static string EscapeCode(string code)
        {
            var escaped = code.Replace("'", "'\\''");
            Console.WriteLine($"[DEBUG] Escaped code: {escaped}");
            return escaped;
        }

        private async Task WaitForPodReady(string podName, CancellationToken cancellationToken)
        {
            while (true)
            {
                var pod = await _k8s.CoreV1.ReadNamespacedPodStatusAsync(podName, "default", cancellationToken: cancellationToken);
                var phase = pod.Status.Phase;
                Console.WriteLine($"[DEBUG] Pod status: {phase}");
                if (phase == "Succeeded" || phase == "Failed")
                    break;

                await Task.Delay(500, cancellationToken);
            }
        }

        private (string image, string[] command) GetContainerSpec(Languages language, string code)
        {
            var spec = language switch
            {
                Languages.CCharp => (
                    "mcr.microsoft.com/dotnet/sdk:8.0",
                    new[]
                    {
                    "bash", "-c",
                    "export DOTNET_SKIP_FIRST_TIME_EXPERIENCE=1; " +
                    "export DOTNET_CLI_TELEMETRY_OPTOUT=1; " +
                    "mkdir app && cd app && " +
                    "dotnet new console --force -n TestApp && " +
                    "cd TestApp && " +
                    $"echo '{EscapeCode(code)}' > Program.cs && " + 
                    "dotnet run 2>&1"                               
                    }
                ),

                Languages.Java => (
                    "openjdk:20",
                    new[] { "bash", "-c", $"echo '{EscapeCode(code)}' > Main.java && javac Main.java && java Main" }
                ),
                Languages.CPlusPlus => (
                    "gcc:12",
                    new[] { "bash", "-c", $"echo '{EscapeCode(code)}' > main.cpp && g++ main.cpp -o main && ./main" }
                ),
                Languages.NodeJs => (
                    "node:20",
                    new[] { "bash", "-c", $"echo '{EscapeCode(code)}' > index.js && node index.js" }
                ),
                _ => throw new NotSupportedException($"Language {language} is not supported")
            };

            Console.WriteLine($"[INFO] Container spec for language {language}");
            return spec;
        }
    }
}
