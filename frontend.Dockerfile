FROM oven/bun:1

RUN useradd -m -s /bin/bash codeinease
USER codeinease
WORKDIR /home/codeinease/app/frontend

COPY --chown=codeinease ./frontend .

RUN bun install
RUN bun run build

EXPOSE 4173
CMD ["bun", "run", "preview", "--", "--host", "0.0.0.0", "--port", "4173"]