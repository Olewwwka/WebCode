FROM mcr.microsoft.com/dotnet/sdk:7.0

RUN apt-get update && apt-get install -y \
    bash \
    coreutils \
    jq \
    && rm -rf /var/lib/apt/lists/*

COPY run.sh /workspace/run.sh
RUN chmod +x /workspace/run.sh

WORKDIR /workspace

ENV DOTNET_SKIP_FIRST_TIME_EXPERIENCE=1
ENV DOTNET_CLI_TELEMETRY_OPTOUT=1
ENV DOTNET_NOLOGO=1

ENTRYPOINT ["/workspace/run.sh"]

