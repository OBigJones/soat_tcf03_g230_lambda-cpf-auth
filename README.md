# soat_tcf03_g230_lambda-cpf-auth

Lambda serverless para autenticação/consulta de cliente via CPF (API Gateway + Cognito).

Esta função:
- expõe duas rotas via API Gateway:
  - `POST /auth/guest`: emite um JWT para uso "guest" (sem usuário no Cognito).
  - `POST /auth/cpf`: garante a existência do usuário no **Cognito User Pool** pelo CPF (custom attribute), e emite um JWT de “customer”.
- assina o JWT com uma **chave simétrica** armazenada no **AWS Secrets Manager**.
- usa **Cognito (cognito-idp)** para `ListUsers` e `AdminCreateUser`.

> **Runtime**: .NET 8 (C#)  
> **Formato de evento**: API Gateway HTTP API (v2 proxy integration)

---

## Arquitetura (resumo)

1. **/auth/guest**
   - Gera um `subject` do tipo `guest:<guid>` e emite um token com `role=guest`.
   - **Não** cria usuário no Cognito.

2. **/auth/cpf**
   - Recebe `{ cpf, name?, email? }`.
   - Busca um usuário no Cognito por `custom:cpf`.  
     - Se não existir, cria (`AdminCreateUser` com `MessageAction=SUPPRESS`) e adiciona atributos opcionais (`name`, `email`) **se enviados**.
   - Emite JWT com `sub=<cpf>`, `role=customer`, `name` (se enviado ou encontrado).

3. **JWT**
   - Assinado com chave (HMAC-SHA256) vinda do **Secrets Manager**.
   - Padrão de claims:
     - `sub` (CPF ou guest-id)
     - `role` (`guest` | `customer`)
     - `name` (opcional)
   - TTL padrão: **900 segundos (15min)**.

---

## Pré-requisitos

- **.NET 8 SDK**
- **AWS CLI** configurada com uma conta/perfil
- **AWS Cognito**:
  - Um **User Pool** (ex.: `us-east-1_XXXX`).
  - Um **Client (App Client)** com `ClientId` (será a **audience** do JWT Authorizer no API Gateway).
  - Um **atributo customizado**: `custom:cpf` (string).  
    > *Dica:* na sua configuração do User Pool, deixe **e-mail** e **name** *não obrigatórios*, pois a função permite cadastro por CPF apenas, quando necessário.
- **AWS Secrets Manager**:
  - Um segredo contendo **somente** a chave simétrica de assinatura do JWT (string).
  - Nome do segredo → usado em `JWT_SECRET_NAME`.

---

## Variáveis de ambiente (Lambda)

A função lê as seguintes variáveis (com defaults entre parênteses):

- `USER_POOL_ID` — **obrigatório**. ID do User Pool (ex.: `us-east-1_XXXX`).
- `JWT_SECRET_NAME` — nome do segredo no Secrets Manager (default: `soat/jwt-secret`).
- `JWT_ISSUER` — issuer a ser gravado no token (default: `soat-auth`).
- `JWT_AUDIENCE` — audience a ser gravado no token (default: `soat-clients`).

> **Importante:** o **Authorizer JWT do API Gateway** deve usar **Issuer** e **Audience** compatíveis com os campos do token.  
> Se você usar Cognito Authorizer, o **audience** deve ser o **ClientId** do App Client do seu User Pool.

---

## Permissões (IAM) da Role da Lambda

Anexe uma role com, no mínimo:

- **Logs**: `AWSLambdaBasicExecutionRole` (logs no CloudWatch).
- **Secrets Manager**: `secretsmanager:GetSecretValue` no segredo indicado por `JWT_SECRET_NAME`.
- **Cognito**:
  - `cognito-idp:ListUsers`
  - `cognito-idp:AdminCreateUser`

Exemplo de política inline (ajuste ARNs/region/account):

<pre>```json
{
  "Version": "2012-10-17",
  "Statement": [
    {
      "Sid": "ReadJwtSecret",
      "Effect": "Allow",
      "Action": ["secretsmanager:GetSecretValue"],
      "Resource": "arn:aws:secretsmanager:us-east-1:<ACCOUNT_ID>:secret:<SEU_SECRET_NAME>*"
    },
    {
      "Sid": "CognitoUserOps",
      "Effect": "Allow",
      "Action": [
        "cognito-idp:ListUsers",
        "cognito-idp:AdminCreateUser"
      ],
      "Resource": "arn:aws:cognito-idp:us-east-1:<ACCOUNT_ID>:userpool/<USER_POOL_ID>"
    }
  ]
}
</pre>

## 🔄 Workflow de Branches e Versionamento

Este repositório segue um **GitFlow simplificado** para garantir qualidade de código, rastreabilidade e versionamento claro.

### Branches principais
- **`develop`** → branch padrão para integração de features (integração contínua).
- **`main`** → branch de produção, somente recebe merges via PR de `release/*` ou `hotfix/*`.

### Branches auxiliares
- **`feature/*`** → novas funcionalidades.  
  - Ex.: `feature/cpf-validation`  
  - Sempre partem da `develop`.  
  - PR → `develop`.

- **`release/x.y.z`** → preparação de uma nova versão.  
  - Ex.: `release/0.1.0`  
  - Criada a partir de `develop`.  
  - Ajustes de versão/changelog.  
  - PR → `main`.

- **`hotfix/x.y.z`** → correções emergenciais em produção.  
  - Ex.: `hotfix/0.1.1`  
  - Criada a partir de `main`.  
  - Após merge em `main`, sincronizar de volta para `develop`.
