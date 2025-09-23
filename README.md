# soat_tcf03_g230_lambda-cpf-auth
Lambda serverless para autenticação/consulta de cliente via CPF (API Gateway + Cognito).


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

### Fluxo resumido
1. Desenvolvedores criam branches `feature/*` a partir de `develop`.  
2. Merge em `develop` sempre via Pull Request.  
3. Quando a versão está estável, criar `release/x.y.z` a partir de `develop`.  
4. Abrir PR da `release/x.y.z` para `main`.  
5. Após merge em `main`, criar uma **tag `vX.Y.Z`** manualmente:  
   ```bash
   git tag v0.1.0
   git push origin v0.1.0
6. Sincronizar main de volta em develop via Pull Request.
