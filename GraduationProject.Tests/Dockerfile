FROM mcr.microsoft.com/mssql/server:2022-latest


ENV ACCEPT_EULA=Y

# Restoring done in build of image, so we need to identify the transaction_logs and data for the database 
ARG DATA_NAME=TempEcommerce
ARG LOG_NAME=TempEcommerce_log

RUN --mount=type=secret,id=sa_password,env=MSSQL_SA_PASSWORD \
    --mount=type=bind,source=small.bak,target=/var/opt/mssql/backup/TempEcommerce.bak \
    /opt/mssql/bin/sqlservr & \
    SQL="/opt/mssql-tools18/bin/sqlcmd -C -b -S localhost -U sa -P $MSSQL_SA_PASSWORD"; \
    for i in $(seq 1 60); do $SQL -Q "SELECT 1" && break; sleep 2; done; \
    $SQL -Q "RESTORE DATABASE ecommerce FROM DISK='/var/opt/mssql/backup/TempEcommerce.bak' WITH MOVE '$DATA_NAME' TO '/var/opt/mssql/data/ecommerce.mdf', MOVE '$LOG_NAME' TO '/var/opt/mssql/data/ecommerce_log.ldf'" && \
    { $SQL -Q "SHUTDOWN" || true; } && wait && \
    rm -rf /var/opt/mssql/data/temp* /var/opt/mssql/log/*

