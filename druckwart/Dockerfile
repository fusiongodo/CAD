FROM python:3.12-slim
RUN apt-get update && apt-get install -y --no-install-recommends git openssh-client ca-certificates \
    && rm -rf /var/lib/apt/lists/* && pip install --no-cache-dir pillow numpy
ENV PYTHONUNBUFFERED=1 TZ=Europe/Berlin DRUCKWART_DATEN=/data \
    GIT_SSH_COMMAND="ssh -i /data/ssh/id_ed25519 -o StrictHostKeyChecking=accept-new -o IdentitiesOnly=yes"
RUN apt-get update && apt-get install -y --no-install-recommends tzdata && rm -rf /var/lib/apt/lists/*
COPY start.sh /start.sh
CMD ["sh", "/start.sh"]
