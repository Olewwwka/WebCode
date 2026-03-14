FROM node:20

RUN apt-get update && apt-get install -y \
    bash \
    coreutils \
    jq \
    && rm -rf /var/lib/apt/lists/*

COPY run.sh /workspace/run.sh
RUN chmod +x /workspace/run.sh

WORKDIR /workspace

ENV npm_config_audit=false
ENV npm_config_fund=false

ENTRYPOINT ["/workspace/run.sh"]

