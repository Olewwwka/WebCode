FROM golang:1.21

RUN apt-get update && apt-get install -y \
    bash \
    coreutils \
    jq \
    && rm -rf /var/lib/apt/lists/*

COPY run.sh /workspace/run.sh
RUN chmod +x /workspace/run.sh

WORKDIR /workspace

ENV GOTELEMETRY=off

ENTRYPOINT ["/workspace/run.sh"]

