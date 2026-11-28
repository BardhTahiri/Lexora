\getenv runtime_password LEXORA_RUNTIME_PASSWORD
CREATE ROLE lexora_app LOGIN PASSWORD :'runtime_password';
GRANT CONNECT ON DATABASE lexora TO lexora_app;
GRANT USAGE ON SCHEMA public TO lexora_app;
