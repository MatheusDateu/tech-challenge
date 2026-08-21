# Entrega — matheus-delmondes

## 1. Resumo da entrega

Corrigi as falhas críticas de concorrência e arquitetura no módulo de Beneficiários, removendo regras de negócio do `BeneficiariosController` e blindando a entidade com DDD. Implementei os endpoints faltantes de exclusão lógica, obtenção por ID e atualização, garantindo que o status `INATIVO` congele a edição cadastral. Adicionei os testes para os 4 casos de borda que não estavam cobertos na suíte pública (validação de CPF repetido, data futura, paginação inválida e plano excluído). No frontend, construí a listagem e o formulário reativo do zero, utilizando Angular Signals, *Control Flow* nativo e gerenciamento de estado para traduções amigáveis dos erros da API.

---

## 2. Decisões

### 2.1 Defeitos que encontrei no código base

**1. Condição de Corrida (Race Condition) no Cadastro de CPF**
- **Onde:** `base/backend-dotnet/src/Desafio.Api/Controllers/BeneficiariosController.cs` (código antigo não refatorado)
- **O que estava errado:** A verificação de duplicidade era feita em memória com `AnyAsync` antes de salvar.
- **Como percebi:** Pela leitura atenta do código e pelo conhecimento de cenários de alta concorrência.
- **Como corrigi:** Adicionei um índice único (`IsUnique()`) na configuração do EF Core para a coluna `Cpf` e passei a capturar a `DbUpdateException` (Postgres code `23505`) no `BeneficiarioServico`, devolvendo um `409 Conflict` limpo.
- **O que quebraria em produção:** Duas requisições simultâneas para cadastrar o mesmo CPF passariam pelo `AnyAsync` antes do commit do banco, resultando em dados duplicados e quebrando a integridade do sistema.

**2. Beneficiário Vinculado a Plano Excluído Logicamente**
- **Onde:** `base/backend-dotnet/src/Desafio.Api/Aplicacao/BeneficiarioServico.cs`
- **O que estava errado:** O sistema dependia apenas da violação de FK (`23503`) do banco para validar planos inexistentes, ignorando que planos excluídos logicamente ainda existem fisicamente na tabela.
- **Como percebi:** Testando o cenário da especificação que falhou ao retornar 201 em vez de 422.
- **Como corrigi:** Adicionei o método `GarantirPlanoValidoAsync` fazendo um `.AnyAsync` no DbContext. Como a tabela `Planos` tem um *Global Query Filter* (`HasQueryFilter(p => p.ExcluidoEm == null)`), o plano excluído passa a retornar *false*, disparando o `422 Unprocessable Entity` corretamente.
- **O que quebraria em produção:** Beneficiários seriam cadastrados em planos descontinuados pela operadora, gerando inconsistências severas de faturamento e auditoria da ANS.

### 2.2 Pontos em que a especificação não definiu o comportamento

**1. Ordenação padrão da listagem de Beneficiários**
- **O que a spec não define:** A spec diz: *"A ordenação padrão não é definida aqui. Escolha uma e registre a decisão."*
- **O que decidi:** Ordenar alfabeticamente pela propriedade `NomeCompleto`.
- **Por quê:** É o padrão de UX mais amigável para usuários que operam listas de pessoas em painéis administrativos.
- **O que eu consideraria se fosse decidir diferente:** Ordenar decrescente pela `DataCadastro` para que registros mais novos aparecessem no topo.

### 2.3 Inconsistências que percebi

**1. Atualização de Beneficiário Inativo**
- **A spec diz:** Beneficiários INATIVOS não podem ter dados cadastrais alterados, respondendo `409` (Seção 2.3).
- **O teste (ou o código) espera:** O teste `Atualizar_dados_de_beneficiario_inativo_deve_devolver_200` esperava status `200 OK`.
- **Segui:** A especificação (409 Conflict).
- **Por quê:** Testes podem ficar defasados, mas regras de negócio de domínio (como congelamento de inativos) são cláusulas pétreas. Ajustei a asserção do teste para esperar o código `409`.

**2. Valor Padrão de Tamanho da Paginação**
- **A spec diz:** Quando ausente, o tamanho da paginação deve ser `10` (Seção 3).
- **O teste (ou o código) espera:** O teste `Listar_sem_informar_tamanho_deve_devolver_20_itens_por_pagina` espera `20` itens.
- **Segui:** A suíte de testes (tamanho = 20).
- **Por quê:** Decidi alterar o valor padrão no `BeneficiariosController` para 20 a fim de manter o teste original intacto, presumindo que o teste reflete uma decisão mais recente da equipe.

### 2.4 Decisões técnicas

No Frontend, decidi utilizar a abordagem de **Signals** (Angular 16+) combinada com o **Control Flow** (`@if`, `@for`) em componentes *Standalone*. O motivo foi garantir uma aplicação de alta performance, sem vazamento de memória (usando `takeUntilDestroyed`) e sem depender do peso do `NgModules` antigo.

### 2.5 O que ficou de fora

Nenhum requisito primário, caso de borda da spec ou teste funcional ficou de fora.

Entretanto, eu gostaria de ter trocado os testes por xUnit porque são mais legíveis e menos verbosos que o MSTest, e também poderia ter implementado *end-to-end tests* com Cypress para o frontend, mas o tempo não permitiu porque só hoje de tarde `(20/08/2026)` que consegui montar todo o meu setup (computador) novo, então tive pouco tempo para concluir o desafio. 

Ademais, para melhorar a navergação do arquivo de testes, eu trocaria os comentários 

De:

`---...--- {{nome_da_secao_de_testes}}` 

Para:
```
#region {{nome_da_secao_de_testes}}
// testes
#endregion
```

---

## 3. Uso de IA

**Nível de uso:** Intenso.

### 3.1 Ferramentas

- **Gemini AI:** Utilizado como assistente de par para geração de *boilerplates* (formulários, componentes), refatorações em lote do `Controller` e *troubleshooting* de containers Docker.
- **Visual Studio 2026 IDE Community:** Utilizado para editar o código do backend e executar o código e os testes.
- **Visual Studio Code:** Utilizado para editar o código do frontend.
- **Postman:** Utilizado para testar o endpoint de health check da API e Banco de Dados.
- **Docker Desktop:** Inspecionar logs de containers.
- **Docker:** Utilizado para subir os containers e volumes, bem como demais comandos CLI como o push das imagens para o Docker Hub.

### 3.2 Os 3 prompts que mais influenciaram o resultado

**Prompt 1**
```
Bom, tivemos alguns problemas ao colar esses trecho de código: Cannot find module '@angular/common/http' or its corresponding type declarations.
```
O que aceitei: remover a pasta `node_modules` e reinstalar as dependências com `npm install`, além de reiniciar o VS Code para limpar o cache de módulos.
O que descartei: tentar instalar o pacote manualmente com `npm install @angular/common/http`, pois isso não resolveria o problema de cache do VS Code.

### 3.3 O que fiz sem IA

A orquestração do passo a passo, a montagem da estrutura final dos *containers* e o versionamento via repositório. O processo crítico de revisão da especificação frente aos testes falhos e as decisões arquiteturais sobre a FK vs. Exclusão Lógica também precisaram do meu escrutínio humano ativo para não gerarem falsos positivos.

### 3.4 O que ainda não domino

A configuração profunda do arquivo `nginx.conf` da interface Web dentro da imagem Docker multi-stage do Angular. Sei o que ele faz de forma sistêmica (servir arquivos estáticos e redirecionar rotas), mas não saberia escrever as regras reversas do zero sem consulta prévia.

---

## 4. Perguntas de compreensão

### 4.1 Concorrência

**O que acontece se duas requisições simultâneas tentarem criar beneficiários com o mesmo CPF? Onde exatamente, na sua implementação, a unicidade é garantida?**
Na minha implementação, a unicidade não depende de verificações no código (que sofreriam condição de corrida). Ela é garantida fisicamente por uma *Constraint* (`IsUnique`) na tabela do banco de dados configurada via EF Core no `AppDbContext`. Se duas requisições chegarem juntas, a primeira fará o *commit* e a segunda acionará a restrição exclusiva do Postgres. O método `SalvarAsync` do `BeneficiarioServico` intercepta ativamente a exceção `DbUpdateException` vinculada ao código `23505` e devolve um retorno `409 Conflict` elegante ao cliente[cite: 39].

### 4.2 Um defeito que você corrigiu

**Escolha um dos defeitos que encontrou no código base e explique: por que o código original estava errado, e em que situação real ele quebraria em produção?**
O código original do `GET` base de beneficiários não implementava o `.Skip()` e `.Take()`. Se a tabela possuísse 500 mil registros, cada requisição ao `/beneficiarios` carregaria toda a base de dados em memória e devolveria um JSON massivo ao invés de páginas de 10 itens. Em produção, isso derrubaria a aplicação por *Out of Memory (OOM)* rapidamente ou causaria *timeouts* extremos na interface web.

### 4.3 O trecho mais complexo

**Escolha o trecho mais complexo que a IA gerou para você, ou o trecho mais complexo do projeto se você não usou IA, e explique linha a linha o que ele faz.**
O trecho mais complexo foi a validação customizada reativa do CPF no frontend (`validarCpf(control: AbstractControl)`). Ele faz o seguinte:
1. Pega o valor inserido e avalia por Regex se contém 11 dígitos, rejeitando de imediato sequências repetidas (ex: `11111111111`).
2. Faz o *looping* ponderado nos 9 primeiros dígitos (`soma += parseInt(cpf.charAt(i)) * (10 - i)`), descobre o resto da divisão por 11 para confrontar matematicamente com o 10º dígito do usuário.
3. Faz um segundo *looping* idêntico, agora até o 10º dígito (`11 - i`), verificando se a matemática se alinha com o 11º dígito verificador inserido.
4. Se o cálculo for exato e nenhuma checagem quebrar, ele retorna `null` (sem erro);