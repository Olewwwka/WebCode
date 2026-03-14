FROM python:3.11

RUN apt-get update && apt-get install -y \
    bash \
    coreutils \
    jq \
    && rm -rf /var/lib/apt/lists/*

COPY run.sh /workspace/run.sh
RUN chmod +x /workspace/run.sh

WORKDIR /workspace

ENV PIP_NO_CACHE_DIR=1

ENTRYPOINT ["/workspace/run.sh"]

