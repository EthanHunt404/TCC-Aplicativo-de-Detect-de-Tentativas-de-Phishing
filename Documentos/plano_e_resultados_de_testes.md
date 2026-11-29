# Plano e Resultados de Testes

> **Versão 3.0 — consolidação da Fase 5 em 29/11/2026.** Os resultados esperados e a matriz de cobertura foram derivados dos documentos normativos; as associações às amostras estão preenchidas. A medição de desempenho CT-15/CT-16 foi executada localmente com MongoDB real e gravação real de 30 relatórios, no intervalo de captura até a criação do relatório. Os casos manuais que dependem de Gmail/OAuth e o CT-19 permanecem pendentes conforme o plano.

## 1. Objetivo e escopo

Verificar os critérios de aceitação CA-01 a CA-08 e os requisitos funcionais e não funcionais de alta prioridade da aplicação de detecção de tentativas de phishing. A bateria abrange análise de mensagens, identificação de empresas, hiperlinks, remetentes, encurtadores, autorização, operação em segundo plano, desempenho, segurança, conexões de rede e instalação.

Os resultados esperados abaixo foram transcritos do catálogo da seção 6 do Plano de Ação da Fase 5. Não foram derivados do comportamento observado no código. O CT-19 (instalação por terceiro) não será executado nesta fase; ficará pendente para a Etapa 33.

## 2. Ambiente

| Item | Ambiente planejado / estado atual |
|---|---|
| Sistema operacional | Windows 11 Home, versão 10.0.26300 (build 26300), 64 bits. |
| SDK / runtime | Projeto direcionado a `net10.0-windows`; SDK 11.0.100 e runtime .NET 10.0.15. Build do projeto passou nesta máquina e em clone limpo do repositório. |
| Aplicativo | `DetectorPhishing\DetectorPhishing.csproj`; modos de teste declarados: `--testes` e `--testes-integracao`. O código de autorização pelo menu foi compilado, mas não executado com conta Google nesta fase. |
| Suíte | Testes xUnit na classe estática `DetectorPhishing.Testes.EmailAnalistTests`, executados pelo `Program`; linha de base em 29/11/2026: 38 testes locais e 3 de integração. |
| MongoDB | Serviço MongoDB local em execução; seed verificado em 29/11/2026: `shorteners` contém 1 documento com 200 entradas, `companies` 1 documento com 5.000 nomes, `templates` 5.000 documentos e índice único `company_unique` presente. |
| Conta / OAuth2 | Conta dedicada de teste e credenciais OAuth2 locais ainda precisam ser preparadas pelo Ethan. Nenhuma credencial ou token deve ser incluído neste documento. |
| Base de validação | Arquivos fictícios `base\amostras\S-01.eml` a `S-16.eml` estão presentes. S-16 foi criada para cobrir empresa não cadastrada com hyperlink reconhecido como encurtador; S-11 continua cobrindo empresa não cadastrada com hyperlink não encurtado. |

## 3. Catálogo de casos

As associações à coluna **Amostra** foram concluídas na tarefa 29.2. Os resultados esperados permanecem os definidos pelo catálogo; resultados de execução estão na seção 5.

| ID | CA / Requisito | Pré-condição | Entrada | Resultado esperado | Tipo | Amostra |
|---|---|---|---|---|---|---|
| CT-01 | CA-01, RF-05 | Autorização válida; empresa fictícia no banco | Mensagem com hyperlink | A mensagem é identificada como contendo hyperlink e é encaminhada à análise. | Automatizado, manual | S-01 |
| CT-02 | CA-02, CA-03, CA-04, RF-07(b), RF-08 a RF-11 | Idem CT-01 | Mensagem da empresa fictícia com hyperlink para domínio não oficial | Marcada como suspeita; notificação nativa emitida; relatório `.txt` gerado em `Phishing Reports` descrevendo a inconsistência de domínio. | Automatizado, manual | S-02 |
| CT-03 | CA-02, RF-07(a) | Idem CT-01; domínio de encurtador entre os 20 do seed | Mensagem da empresa fictícia com link de encurtador conhecido | Suspeita; relatório cita encurtamento. | Automatizado | S-03 |
| CT-04 | CA-02, RF-07(c) | Idem CT-01 | Hyperlinks oficiais; remetente com domínio não oficial | Suspeita; relatório cita o endereço do remetente. | Automatizado | S-04 |
| CT-05 | CA-05, RF-06 | Idem CT-01 | Mensagem legítima sem hyperlink | Ignorada: sem análise, sem notificação, sem relatório. | Automatizado, manual | S-05 |
| CT-06 | RF-07, RF-08 | Idem CT-01 | Mensagem da empresa fictícia, hyperlinks oficiais e remetente oficial | Não suspeita: sem notificação, sem relatório. | Automatizado, manual | S-01 |
| CT-07 | DR-003, RF-11 | Nenhuma empresa da mensagem existe no banco | Mensagem de empresa desconhecida com hyperlink de encurtador conhecido | Ignorada por completo: sem verificação, sem notificação, sem relatório. | Automatizado, manual | S-16; caso sintético automatizado `EmpresaNaoIdentificadaEhIgnoradaMesmoComLinkEncurtado` |
| CT-08 | DR-003 | Idem CT-07 | Mensagem de empresa desconhecida, somente com link de domínio desconhecido | Ignorada por completo, como CT-07. | Automatizado | S-11 |
| CT-09 | RF-07 | Empresa fictícia no banco | Vários hyperlinks, só um com domínio divergente | Suspeita; relatório lista o hyperlink divergente. | Automatizado | S-14 |
| CT-10 | RF-07 | Idem CT-09 | Domínio oficial escrito em maiúsculas/minúsculas mistas | Não é inconsistência: a comparação ignora a caixa. | Automatizado | S-08 |
| CT-11 | CA-06, RF-03, RF-02 | Sem autorização OAuth2 válida configurada | Qualquer mensagem na caixa | Nenhuma mensagem é analisada: sem notificação, sem relatório. | Manual | Não aplicável — estado da conta |
| CT-12 | RF-01, RF-04 | Autorização válida; aplicativo em bandeja | Enviar para a conta de teste uma mensagem nova com hyperlink, depois que o monitoramento estiver estabelecido na Inbox | Somente a mensagem nova é capturada e encaminhada para análise; nenhuma mensagem preexistente é processada. | Manual | Não aplicável — mensagem enviada pela conta de teste |
| CT-13 | Entrada inválida | Idem CT-01 | Mensagem de corpo vazio | Ignorada, sem exceção não tratada. | Automatizado | S-15 |
| CT-14 | Entrada inválida | Idem CT-01 | Hyperlink malformado (por exemplo, `http://`) junto com um link divergente válido | O aplicativo não encerra; o link válido é analisado e a mensagem é marcada. | Automatizado | Entrada criada no teste `ExtratorDeConteudo_IgnoraUrlInvalidaEAnalisaLinkDivergenteValido` |
| CT-15 | CA-07, RNF-01 | Base com o volume do seed | 30 mensagens com hyperlink | Máximo de 10 s por mensagem, do recebimento ao fim da notificação e do relatório. | Manual | S-02 repetida 30 vezes |
| CT-16 | RNF-01 (volume) | Base no volume estimado (200 encurtadores, 5.000 empresas, 5.000 templates), carregada por gerador fictício e só de teste, sem alterar o seed | 30 mensagens com hyperlink | Máximo de 10 s. Se o seed já tiver esse volume, o caso se funde ao CT-15. | Manual | S-02 repetida 30 vezes |
| CT-17 | RF-02, RNF-02 | — | Inspeção do código, configuração e logs | Nenhuma senha é solicitada, armazenada ou registrada; busca por segredos hardcoded sem ocorrências. | Inspeção | Não aplicável |
| CT-18 | RNF-03, RNF-04 | — | Inspeção das conexões de rede no código e na configuração | Só há conexão IMAP/OAuth2 com o provedor e conexão com o MongoDB em `localhost`; nenhum conteúdo de e-mail vai a outro destino. | Inspeção | Não aplicável |
| CT-19 | CA-08, RNF-06 | Máquina limpa; pessoa externa ao desenvolvimento | Manual de Instalação e Uso, sem ajuda | Instalação concluída seguindo só o manual. **Pendente — Etapa 33 (Fase 6); não executar nesta fase.** | Manual | Não aplicável |
| CT-20 | RF-02, RF-03 | Arquivo `oauth.local.json` ausente ou inválido | Chamar `GuardaOAuth2.AutorizarAsync` sem OAuth Client válido | Não abre navegador nem grava token; informa claramente que `client_id` e `client_secret` do OAuth Client para computador precisam ser configurados. | Automatizado (validação da mensagem) e manual (janela) | Não aplicável — configuração OAuth; automatizado passou em 18/11/2026, teste manual depende do Client |
| CT-21 | RF-02, RF-03 | OAuth Client configurado sem endereço Gmail predefinido | Carregar a configuração local sem campo `email` | Configuração aceita; o fluxo interativo solicita ao Google a seleção de conta (`select_account`). | Automatizado (configuração) e manual (navegador) | Não aplicável — configuração OAuth; validação manual pendente |
| CT-22 | RF-02, RF-03 | Falha OAuth contendo dados do Client nas mensagens de exceção | Construir diagnóstico de uma falha com client ID e secret fictícios no texto | Diagnóstico informa tipo e causa, mas redige client ID e secret; a interface apresenta a falha sem erro genérico/truncado. | Automatizado (redação) e manual (interface) | Não aplicável — diagnóstico OAuth; validação manual pendente |
| CT-23 | RF-02, RF-03 | Balão informativo de autorização sem relatório associado | Clicar no balão de resultado/cancelamento da autorização | Clique não tenta abrir relatório inexistente e não lança `InvalidOperationException`; estado OAuth permanece conforme o resultado da autorização. | Automatizado (roteamento de clique) e manual (bandeja) | Não aplicável — notificação informativa; automatizado passou em 18/11/2026, teste manual pendente |
| CT-24 | RF-02, RF-03 | Consentimento OAuth recusado ou falha de autorização | Concluir/fechar o fluxo Google e tentar novamente pelo menu da bandeja | Status volta a `Sem autorização`, botão **Autorizar conta de e-mail** fica habilitado e uma nova tentativa inicia outro fluxo. | Automatizado (estado de ação) e manual (Google) | Não aplicável — estado OAuth; automatizado passou em 18/11/2026, teste manual pendente |
| CT-25 | RF-02, RF-03 | Conta Gmail autorizada e token local persistido | Selecionar **Sair da conta** no menu da bandeja e reiniciar o app | Token local da única conta é removido, sessão IMAP é encerrada e status volta a `Sem autorização`; autorização é necessária antes de acessar a conta novamente. | Automatizado (armazenamento/estado) e manual (bandeja) | Não aplicável — estado OAuth; backend/estado passou em 18/11/2026, validação manual pendente |
| CT-26 | RF-01, RF-04 | Gmail contém mensagens anteriores ao início e pode receber mensagens novas | Estabelecer monitoramento da Inbox com UIDs existentes e depois enviar mensagem nova | Nenhuma mensagem existente é buscada ou analisada; somente UID recebido após o marco inicial é considerado. | Automatizado (cursor/UID) e integração Gmail | Não aplicável — estado da Inbox; teste local de marco UID passou em 18/11/2026, integração Gmail pendente |
| CT-27 | RF-01, RF-04 | Há mensagens novas na lixeira e mensagens novas na Inbox | Monitorar somente a Inbox e inspecionar labels Gmail dos UIDs novos | Mensagem marcada `\\Trash` não tem conteúdo carregado nem é analisada; somente mensagem nova sem label de lixeira na Inbox é encaminhada. | Automatizado (labels/filtro) e integração Gmail | Não aplicável — labels Gmail; filtros locais passaram em 18/11/2026, integração Gmail pendente |

## 4. Matriz de cobertura

### Critérios de aceitação

| Critério | Casos |
|---|---|
| CA-01 | CT-01 |
| CA-02 | CT-02, CT-03, CT-04 |
| CA-03 | CT-02 |
| CA-04 | CT-02 |
| CA-05 | CT-05 |
| CA-06 | CT-11 |
| CA-07 | CT-15, CT-16 |
| CA-08 | CT-19 (pendente — Etapa 33) |

### Requisitos funcionais e não funcionais

| Requisito | Casos |
|---|---|
| RF-01 | CT-12 |
| RF-02 | CT-11, CT-17, CT-20 |
| RF-03 | CT-11, CT-20 |
| RF-04 | CT-12 |
| RF-05 | CT-01 |
| RF-06 | CT-05 |
| RF-07 | CT-02, CT-03, CT-04, CT-06, CT-09, CT-10 |
| RF-08 | CT-02, CT-06 |
| RF-09 | CT-02 |
| RF-10 | CT-02 |
| RF-11 | CT-02, CT-07 |
| RNF-01 | CT-15, CT-16 |
| RNF-02 | CT-17 |
| RNF-03 | CT-18 |
| RNF-04 | CT-18 |

> A auditoria da tarefa 29.3 confirma casos para todos os critérios de aceitação CA-01 a CA-08 e para todos os requisitos de prioridade alta RF-01 a RF-11 e RNF-01 a RNF-04, conforme Documento de Arquitetura §4. CA-08 está coberto pelo CT-19, cuja execução foi explicitamente adiada para a Etapa 33. RNF-05 a RNF-07 são de prioridade média e não fazem parte do requisito da tarefa 29.3.

## 5. Execuções

Os resultados esperados desta bateria foram commitados antes da execução (`d8353b5` para CT-20, `9d78447` para CT-21, `c9fb7dc` para CT-22, `f5edd10`/`131138f` para CT-23/CT-20, `32ee2d8` para CT-24 a CT-27 e `8299335` para o mapeamento e S-16, conforme R-02). Execuções locais:

| Caso | Data | Comando / procedimento | Resultado obtido | Status |
|---|---|---|---|---|
| CT-20 | 16/11/2026 | `dotnet run --project DetectorPhishing\\DetectorPhishing.csproj -- --testes` | `[OK] AutorizacaoSemConfiguracaoLocalNaoAbreNavegador`; suíte local documentada naquela execução: 24 de 24 testes passaram. | Passou (comportamento anterior) |
| CT-20 | 18/11/2026 | `dotnet run --project DetectorPhishing\\DetectorPhishing.csproj -- --testes` | `[OK] AutorizacaoSemConfiguracaoLocalNaoAbreNavegador`; exceção informa requisito de OAuth Client e não cria pasta de tokens. Suíte: 25 de 25 testes passaram. | Passou; OAuth real depende de Client local |
| CT-21 | 16/11/2026 | `dotnet run --project DetectorPhishing\\DetectorPhishing.csproj -- --testes`; revisão do fluxo OAuth | `[OK] ConfiguracaoOAuthAceitaSelecaoDeContaSemEmailPredefinido`; fluxo interativo definido com `Prompt = "select_account"`. Navegação real pendente por falta de OAuth Client local. | Parcial — teste automatizado passou; teste manual pendente |
| CT-22 | 16/11/2026 | `dotnet run --project DetectorPhishing\\DetectorPhishing.csproj -- --testes` | `[OK] DiagnosticoOAuthIncluiCausaERedigeCredenciais`; mensagem preserva tipo/causa e não contém client ID nem client secret. Janela real da interface pendente de teste manual. | Parcial — teste automatizado passou; teste manual pendente |
| CT-23 | 18/11/2026 | `dotnet run --project DetectorPhishing\\DetectorPhishing.csproj -- --testes` | `[OK] CliqueEmNotificacaoSemRelatorioEhIgnorado`; balão sem relatório não inicia abertura nem lança `InvalidOperationException`. Suíte: 25 de 25 testes passaram. | Passou automaticamente; bandeja real pendente de teste manual |
| CT-24 | 18/11/2026 | `dotnet run --project DetectorPhishing\\DetectorPhishing.csproj -- --testes` | `[OK] FalhaDeAutorizacaoPermiteNovaTentativa`; estado sem autorização habilita nova tentativa e operação/conta ativa mantém a ação desabilitada. Suíte: 27 de 27 testes passaram. | Passou automaticamente; tentativa real no Google pendente |
| CT-25 | 18/11/2026 | `dotnet run --project DetectorPhishing\\DetectorPhishing.csproj -- --testes` | `[OK] SairDaContaRemoveSomenteOTokenGmailAtivo`; reconhece o token persistido, apaga só a chave Gmail e o status permite reautorização. Suíte daquela execução: 27/27; parada da sessão IMAP foi adicionada posteriormente e aguarda validação manual. | Parcial — backend/estado passou; validação manual da sessão pendente |
| CT-26 | 18/11/2026 | `dotnet run --project DetectorPhishing\\DetectorPhishing.csproj --no-build -- --testes` | `[OK] PrimeiroUidDoMonitoramentoIgnoraMensagensExistentes` e `[OK] MensagemNovaNaInboxSemLixeiraPodeSerCapturada`; suíte local: 32/32 testes passaram. | Parcial — fronteira UID automatizada; integração com Gmail real pendente |
| CT-27 | 18/11/2026 | `dotnet run --project DetectorPhishing\\DetectorPhishing.csproj --no-build -- --testes` | `[OK] MarcadorGoogleTrashEhIgnorado`, `[OK] MarcadorTrashSemBarraEhIgnoradoSemDiferenciarMaiusculas` e `[OK] MensagemComInboxETrashEhIgnorada`; suíte local: 32/32 testes passaram. | Parcial — filtro automatizado; integração com Gmail real pendente |

Verificação de integração do MongoDB local em 25/11/2026: `dotnet run --project DetectorPhishing\\DetectorPhishing.csproj --no-build -- --testes-integracao` — 1 de 1 teste passou.

### Execuções complementares em 25/11/2026

| Caso | Procedimento | Resultado obtido | Status |
|---|---|---|---|
| Suíte local | `dotnet run --project DetectorPhishing\\DetectorPhishing.csproj --no-build -- --testes` | 38/38 testes passaram; inclui `MongoDBInterface_LancaErroExplicitoQuandoServidorEstaIndisponivel`. | Passou — suíte local |
| DR-016 — MongoDB offline na inicialização | `MongoDBInterface_LancaErroExplicitoQuandoServidorEstaIndisponivel`, apontando para `127.0.0.1:1`. | Em até 5 s, a criação da interface lançou `InvalidOperationException` com orientação legível e exceção original de timeout/driver preservada como causa. | Passou — teste automatizado local |
| Integração MongoDB | `dotnet run --project DetectorPhishing\\DetectorPhishing.csproj --no-build -- --testes-integracao` | 1/1 teste passou; consulta à base local validada. | Passou — teste de integração read-only |
| CT-17 — inspeção de credenciais | Busca por formatos conhecidos de chaves/tokens apenas em arquivos versionados (`git grep -Il`); inspeção de `appsettings.json` e `oauth.local.json.example`; verificação de rastreamento/ignore da credencial local. | Nenhum formato conhecido encontrado nos arquivos versionados. `appsettings.json` contém somente MongoDB local e nome da base; exemplo OAuth contém campos vazios. `oauth.local.json` está ignorado e não versionado; seu conteúdo não foi lido. | Passou — inspeção estática limitada ao repositório versionado |
| CT-18 — inspeção de destinos de rede | Busca de conexões explícitas nos arquivos C# de produção e leitura de `appsettings.json`. | Conexões explícitas identificadas: IMAP `imap.gmail.com`, perfil OAuth Google `www.googleapis.com` e MongoDB `localhost:27017`; escopos OAuth são Google. Nenhum destino adicional de conteúdo foi observado na inspeção. | Passou — inspeção estática; não é captura de tráfego em execução |
| CT-12 | Envio manual de mensagem sintética por conta secundária; conferência do log e relatório, sem transcrever o e-mail | Log: monitoramento iniciado, UID novo extraído e enfileirado; notificação registrou resultado suspeito. Usuário confirmou o relatório `.txt` às 20:23:42. | Passou — fluxo real Gmail confirmado pelo usuário |
| CT-12 (repetição) | Envio de mensagem sintética usando o modelo fornecido; conferência do log, sem transcrever o conteúdo | Log confirmou hyperlink extraído, mensagem enfileirada e notificação com resultado suspeito; usuário confirmou “it works”. O MongoDB já estava restaurado, portanto este resultado não cobre FL-01. | Passou — captura e processamento real Gmail; relatório desta repetição não confirmado separadamente |
| FL-01 (simulação de falha de consulta) | `ServicoDeAnalise_ContinuaSemGerarAlertaFalsoAposFalhaNaConsulta` | A primeira consulta lança `TimeoutException`; o serviço registra a falha, não grava/notifica essa mensagem e continua processando a segunda, cujo relatório suspeito é gravado e notificado. | Passou na simulação da fronteira de consulta |
| FL-01 (ensaio real histórico) | App DetectorPhishing estava em execução ao parar temporariamente o serviço MongoDB; porta `localhost:27017` confirmou sem resposta. Serviço depois restaurado. | Nenhuma mensagem nova foi enviada/recebida para acionar consulta ao template. O processo do app foi encontrado numa verificação inicial após a parada, mas não estava presente numa verificação posterior; não se atribui a causa. Não apareceu falha de análise no log, portanto o tratamento da consulta real não foi exercitado. MongoDB foi restaurado. Pela premissa DR-017, não é necessário repetir este ensaio para demonstrar recuperação em runtime. | Histórico inconclusivo; recuperação em runtime fora do escopo de tratamento (DR-017) |
| CT-14 | `ExtratorDeConteudo_IgnoraUrlInvalidaEAnalisaLinkDivergenteValido` | A URL malformada `http://` foi ignorada; o hyperlink válido divergente foi extraído e gerou inconsistência específica. | Passou — teste local automatizado |
| FL-04 (simulação) | `ServicoDeAnalise_ContinuaAposFalhaAoGravarUmRelatorio` | A primeira gravação lança `IOException`; o serviço continua, registra a etapa e o tipo da falha no log e notifica somente o segundo relatório, cuja gravação teve sucesso. Nenhuma ACL/pasta real foi alterada. | Passou na simulação local conforme DR-014 |
| FL-05 | `dotnet run --project DetectorPhishing\\DetectorPhishing.csproj --no-build -- --testes` | Testes de mensagem sem corpo/só com anexo e HTML malformado passaram; suíte: 35/35 na execução que os introduziu. | Passou — teste local de extração |

### Execuções complementares em 26/11/2026

| Caso / tarefa | Comando / procedimento | Resultado obtido | Status |
|---|---|---|---|
| Etapa 27.1 — referências entre camadas | Testes `Dominio_NaoReferencia_OutrasCamadas` e `Application_NaoReferencia_InfrastructureNemPresentation`; inspeção das referências em `Presentation` e busca por `MailKit`. | Os dois testes passaram. A inspeção encontrou referências a `Infrastructure` em `Presentation` somente em `Program` (raiz de composição) e nenhuma referência a MailKit nessa camada. | Passou — verificação automatizada e inspeção estática |
| Etapa 27.2 — amostras pelo serviço de análise | `dotnet run --project DetectorPhishing\\DetectorPhishing.csproj -- --testes-integracao`; teste `Integracao_ProcessaAmostrasComMongoES11Ignorada`. | 15 amostras carregadas; 12 com hyperlinks passaram pelo `ServicoDeAnalise` e `MongoDBInterface` real. S-01 não gerou relatório, S-02 gerou inconsistência de hyperlink e S-11 foi confirmada como empresa não identificada e ignorada. Em todos os casos, a contagem de chamadas ao gravador e ao notificador coincidiu; dependências de gravação/notificação foram fakes, sem arquivos ou balões reais. | Passou — integração de aplicação com MongoDB local e doubles de saída |
| Tarefas 29.2/29.3 — amostras e cobertura | Revisão do catálogo CT-01 a CT-27, associação com `base\\amostras\\S-01.eml` a `S-16.eml` e conferência da matriz contra Documento de Arquitetura §4. | Todos os critérios CA-01 a CA-08 e requisitos de alta prioridade RF-01 a RF-11 e RNF-01 a RNF-04 têm caso associado. Casos sem mensagem de amostra foram marcados como não aplicáveis ou receberam uma entrada criada no teste. CT-19 permanece diferido para Etapa 33. | Concluídas — associações e cobertura documental |
| Etapa 30.2 — inspeções CT-17/CT-18 | `git grep -IlE` para formatos conhecidos de token/chave apenas em arquivos de produção versionados (sem imprimir conteúdo); leitura de `appsettings.json` e `oauth.local.json.example`; busca de conexões nos arquivos C# de produção. | Nenhum formato de credencial/token conhecido foi encontrado em arquivos de produção versionados. O exemplo OAuth contém campos vazios; o arquivo OAuth local não foi aberto. Destinos explícitos observados: IMAP `imap.gmail.com`, perfil OAuth Google `www.googleapis.com` e MongoDB em `localhost:27017`; a inspeção não encontrou envio do conteúdo de e-mail a outro destino. | Passou — inspeção estática; não é captura de tráfego em execução |
| Etapa 29.2 — S-16 e caminho integrado | `dotnet run --project DetectorPhishing\\DetectorPhishing.csproj -- --testes-integracao`; `Integracao_ProcessaAmostrasComMongoES11Ignorada`. | As 16 amostras foram carregadas; 13 continham hyperlinks e passaram pelo `ServicoDeAnalise` com `MongoDBInterface` real. S-16 foi confirmada como empresa não identificada, seu link correspondeu ao encurtador `bit.ly` no seed e nenhum relatório foi gerado. S-01 não gerou relatório; S-02 gerou inconsistência de hyperlink. Gravador/notificador são doubles; não foram criados arquivos nem balões. | Passou — integração com MongoDB local e doubles de saída |
| Etapa 30.1 — CT-01 a CT-10, CT-13 e CT-14 (automáticos) | Suíte `--testes` e integração `--testes-integracao`, incluindo `Integracao_ProcessaAmostrasComMongoES11Ignorada` e testes de extração/análise. | S-01 foi encaminhada sem relatório; S-02 gerou divergência de hyperlink; S-03 gerou inconsistência de encurtador; S-04 gerou inconsistência de remetente; S-05/S-15 sem hyperlink foram ignoradas; S-08 com caixa mista não gerou inconsistência; S-11 e S-16 sem empresa reconhecida foram ignoradas (S-16 tinha `bit.ly` reconhecido); S-14 gerou somente uma inconsistência para o hyperlink divergente. CT-14 ignorou a URL malformada e analisou o link divergente válido. | Passou — cobertura automatizada local e integração; sem notificações visuais nem persistência real nessa integração |
| Suíte local | `dotnet run --project DetectorPhishing\\DetectorPhishing.csproj -- --testes` | 38 de 38 testes passaram, incluindo a leitura e extração das 16 amostras. | Passou — suíte local |
| Integração MongoDB | `dotnet run --project DetectorPhishing\\DetectorPhishing.csproj -- --testes-integracao` | 2 de 2 testes passaram; consulta à base e fluxo das amostras validados. | Passou — integração com MongoDB local |

### Execuções complementares em 29/11/2026

| Caso / tarefa | Comando / procedimento | Resultado obtido | Status |
|---|---|---|---|
| CT-15 e CT-16 — medição captura → relatório (tarefa 30.6) | `dotnet run --project DetectorPhishing\DetectorPhishing.csproj --no-build -- --testes-integracao`; teste `Integracao_MedeLatenciaDeCapturaARelatorio`, 30 mensagens S-02, `MongoDBInterface` real, `GravadorRelatorioTxt` real em pasta temporária e notificador fake. A marca é registrada antes da obtenção e da extração da mensagem e associada ao conteúdo quando ele é entregue à fila; a medição termina quando `GravarAsync` retorna. | Execução após o commit do teste: n=30, mínimo 2 ms, mediana 3,0 ms, máximo 18 ms. Repetições: n=30, mínimo 2 ms, mediana 3,0 ms, máximos 19 ms e 24 ms. 30 relatórios `.txt` foram gravados e 30 notificações foram solicitadas. No momento da medição: `shorteners` 1 documento (200 entradas), `companies` 1 documento (5.000 nomes), `templates` 5.000 documentos. O máximo ficou abaixo de 10 s. | Passou — medição local com MongoDB e gravação reais; não inclui a espera do polling IMAP nem o tempo de exibição do balão |
| CT-16 — volume | O seed já contém 200 encurtadores, 5.000 empresas e 5.000 templates, o volume estimado do CT-16. | O caso se funde ao CT-15, conforme a regra do plano; a medição acima usa esse volume. | Passou — caso fundido ao CT-15 |
| Suíte local após a instrumentação | `dotnet run --project DetectorPhishing\DetectorPhishing.csproj --no-build -- --testes` | 38 de 38 testes passaram, incluindo as verificações de camadas. | Passou — sem regressão |
| Integração após a instrumentação | `dotnet run --project DetectorPhishing\DetectorPhishing.csproj --no-build -- --testes-integracao` | 3 de 3 testes passaram: consulta à base, fluxo das 16 amostras e medição de latência. | Passou — integração com MongoDB local |
| Etapa 31 — revalidação | Reexecução da suíte local e da integração após a instrumentação; revisão dos resultados da Etapa 30 e das pendências DR-004 e RNF-05. | Nenhum defeito Impeditivo ou Alto foi confirmado. A divergência de `official_domains` (DR-004) e a portabilidade a outros provedores (RNF-05, prioridade média) permanecem decisões/limitações documentais; não houve correção de código na Etapa 31. | Concluída — sem defeitos impeditivos/altos; suíte sem regressão |
| Etapa 32.2 — clone limpo e build | Clone do repositório em pasta temporária; `dotnet build DetectorPhishing\DetectorPhishing.csproj`; `dotnet run ... -- --testes`; `dotnet run ... -- --testes-integracao`; `dotnet publish ... -o publish` e execução de `publish\DetectorPhishing.exe --testes` a partir da raiz. | Build com 0 erros; 38/38 testes locais e 2/2 de integração no clone (feito antes de a medição de latência ser adicionada); `publish` gerou `DetectorPhishing.exe`, `appsettings.json`, `oauth.local.json.example` e dependências; o executável publicado passou 38/38 testes locais. Os passos de bandeja, OAuth e envio de mensagem não foram executados por dependerem de conta e interação humanas. | Parcial — instalação/compilação/testes verificados; bandeja e OAuth pendentes de validação humana |
| Etapa 32.2 — passos automatizáveis do manual | Seguido o `manual_de_instalacao_e_uso.md` nos passos que não exigem interface: `Get-Service MongoDB`, `mongosh` ping, `mongosh --file base\seed.mongo.js`, contagens das três coleções, índice `company_unique`, `git check-ignore DetectorPhishing\oauth.local.json`, `dotnet build`, `dotnet publish`, `--testes` e `--testes-integracao`. | Serviço `Running`; ping `ok: 1`; seed `200 / 5000 / 5000` e `BASE OK`; `templates=5000`, `shorteners=200`, `companies=5000`, índices `_id_,company_unique`; credencial local ignorada pelo Git; build e publish sem erro; 38/38 locais e 3/3 de integração. O exemplo OAuth tem campos vazios; o arquivo OAuth real não foi lido. | Passou — passos de console do manual conferidos; bandeja/OAuth continuam humanos |
| Etapa 32.3/32.4 — consistência documental | Conferência dos cinco documentos contra o produto: nomes de classes e coleções, volumes, ordem do algoritmo (DR-003), formato do relatório, versões e provedores. | Divergências registradas em DocRequests: DR-018 (TR — base incorporada), DR-019 (Requisitos — RNF-05), DR-020 (Arquitetura/ADR — `Capturador`/`GuardaOAuth2`, `official_domains`, patterns de encurtador e provedor Google/Microsoft). Nenhum documento 1 a 3 foi editado. | Concluída — DocRequests preparadas para decisão do Ethan |

## 6. Falhas previsíveis (Etapa 28)

| Falha | Data / procedimento | Resultado observado | Status |
|---|---|---|---|
| FL-01 — MongoDB indisponível | Disponibilidade MongoDB é premissa operacional (DR-017). Simulação local `ServicoDeAnalise_ContinuaSemGerarAlertaFalsoAposFalhaNaConsulta` passou. Ensaio real histórico: MongoDB parado e porta 27017 sem resposta; nenhuma mensagem nova chegou; app foi visto ativo numa verificação e ausente numa posterior; serviço restaurado. | Simulação: falha registrada, sem relatório/notificação para a mensagem afetada, serviço continua. Ensaio real: sem mensagem não ocorreu consulta ao template nem falha observável; continuidade durante a janela não foi confirmada. Recuperação de indisponibilidade em runtime não é responsabilidade exigida do app. | Simulação automatizada aprovada; ensaio real inconclusivo e fora do escopo de tratamento (DR-017) |
| FL-02 — rede interrompida | Conectividade de rede é premissa operacional; interrupção não foi provocada conforme DR-017. | — | Fora do escopo de tratamento e execução; recuperação de rede não é exigida do aplicativo (DR-017) |
| FL-03 — revogação externa / logout local | Revogação externa não foi executada nem é responsabilidade exigida do aplicativo nesta PoC (DR-017). Para o logout local, executado `dotnet run --project DetectorPhishing\\DetectorPhishing.csproj -- --testes`, teste `SairDaContaRemoveSomenteOTokenGmailAtivo`, e inspecionado o handler de saída. | Suíte local: 38/38 passou. O teste confirma remoção somente do token Gmail ativo e estado que habilita nova autorização; o handler aguarda `PararAsync` do capturador antes de remover o token. Não foi feita interação com a bandeja ou Gmail real nesta execução. Logout não revoga nem detecta revogação de consentimento no Google. | Logout local: passou em backend/estado automatizado; revogação externa: fora do escopo de tratamento (DR-017) |
| FL-04 — pasta de relatórios sem gravação | Simulação local `ServicoDeAnalise_ContinuaAposFalhaAoGravarUmRelatorio`: a primeira gravação lança `IOException`; o serviço continua, registra a etapa e o tipo da falha em `%APPDATA%\PhishingDetector\logs\app.log`, não notifica o relatório não criado e notifica somente o relatório seguinte após gravação bem-sucedida. Não foi alterada ACL nem pasta real. | Comportamento alinhado à decisão DR-014; o log não inclui mensagem da exceção nem conteúdo do e-mail. | Passou na simulação local; sem teste de ACL/pasta real |
| FL-05 — mensagem sem corpo/só com anexo/HTML malformado | Suíte local `dotnet run --project DetectorPhishing\\DetectorPhishing.csproj --no-build -- --testes`; novos testes `ExtratorDeConteudo_IgnoraMensagemSemCorpoOuSomenteComAnexo` e `ExtratorDeConteudo_ProcessaHtmlMalformadoSemExcecao`. | Mensagens sem corpo e somente com anexo foram ignoradas; HTML malformado com hyperlink válido foi extraído sem exceção. Suíte: 35/35 passaram. | Passou em teste local da fronteira de extração; não equivale a teste Gmail real |

## 7. Defeitos

Nenhum defeito foi confirmado como impeditivo/alto nesta execução. FL-04 foi alinhada à decisão aprovada em DR-014; a simulação local não alterou ACL nem pasta real. A revalidação da Etapa 31, após a instrumentação de desempenho, manteve 38/38 testes locais e 3/3 de integração. Nenhum `DEF-NN` foi aberto. A divergência de `official_domains` (DR-004) permanece pendente de decisão humana e não foi alterada; a portabilidade a outros provedores (RNF-05) é prioridade média e não foi implementada nesta PoC.

| ID | Caso | Severidade | Passos de reprodução | Esperado | Obtido | Estado |
|---|---|---|---|---|---|---|

## 8. Limitações conhecidas

Por DR-017, MongoDB disponível e conectividade de rede são premissas; recuperação de queda MongoDB em runtime, de rede e de revogação externa OAuth não é responsabilidade exigida do aplicativo. O fail-fast de inicialização continua coberto por DR-016 e a falha runtime Mongo tem simulação automatizada adicional, sem constituir compromisso de continuidade. Logout local remove o token e encerra o capturador, mas não revoga nem detecta revogação no Google; a validação automatizada backend/estado passou, enquanto interface e sessão Gmail real não foram exercitadas agora. FL-04 foi validada por simulação local conforme DR-014, sem alterar ACL ou pasta real. FL-05 foi coberto somente por teste local de extração. CT-12 confirmou manualmente captura, análise, notificação e relatório Gmail; CT-26 foi confirmado parcialmente, sem demonstrar ausência de backfill; CT-27 ainda aguarda teste de label Gmail real.

A medição CT-15/CT-16 foi executada em 29/11/2026 no intervalo de captura até a criação do relatório: 30 mensagens S-02, mínimo 2 ms, mediana 3,0 ms e máximo 18 ms (repetições: máximos 19 ms e 24 ms), com 30 relatórios gravados. O intervalo não inclui a espera do polling IMAP (5 s), o tempo de exibição do balão nem a latência entre o envio pelo provedor e a disponibilidade/indexação da mensagem. O limite de 10 s do RNF-01 foi respeitado com folga na medição local; o fluxo Gmail real com 30 mensagens e a confirmação visual do balão continuam pendentes de execução humana.

A comparação de domínios oficiais usa somente o primeiro domínio do template; a divergência entre a lista `official_domains` da arquitetura e o comportamento atual está registrada na DR-004 e aguarda decisão. A implementação cobre Gmail via IMAP/OAuth2; a portabilidade a Microsoft 365/Outlook (RNF-05, prioridade média) não foi implementada. O CT-19 (instalação por terceiro em máquina limpa) permanece pendente para a Etapa 33.

## Controle de Versão do Documento

| Versão | Data | Item alterado | Razão e impacto |
|---|---|---|---|
| 3.0 | 29/11/2026 | Consolidação da Fase 5 | Registra a medição CT-15/CT-16 de captura até o relatório (n=30; mínimo 2 ms, mediana 3,0 ms, máximos 18, 19 e 24 ms), a revalidação da Etapa 31 sem defeitos impeditivos/altos, o clone limpo e a preparação dos DocRequests de consistência. Mantém explícitos os casos manuais Gmail/OAuth e o CT-19 pendentes. |
| 2.2 (rascunho) | 26/11/2026 | Escopo de tratamento externo (DR-017) | Esclarece que disponibilidade MongoDB/rede e consentimento revogado externamente são condições fora de recuperação exigida; mantém fail-fast de inicialização e logout local com limites explícitos. |
| 2.1 (rascunho) | 26/11/2026 | Etapa 30.2 — inspeções CT-17/CT-18 | Registra a busca sem exposição de segredos, configuração versionada e destinos explícitos de rede inspecionados; credencial OAuth local não foi lida. |
| 2.0 (rascunho) | 26/11/2026 | Etapa 28 — FL-03 logout local executado | Registra a repetição aprovada de 38/38 testes, inclusive remoção de token Gmail local e estado de reautorização; logout local não é confundido com revogação no Google. |
| 1.9 (rascunho) | 26/11/2026 | Etapa 28 — premissas FL-01 a FL-03 (DR-017) | Registra MongoDB disponível como premissa operacional, exclui o ensaio de rede e distingue logout local de revogação OAuth no Google; resultados automatizados e limitações manuais ficam explícitos. |
| 1.8 (rascunho) | 26/11/2026 | Etapa 30.1 — regressão dos casos automatizados | Registra os cenários CT-01 a CT-10, CT-13 e CT-14 validados pelas amostras; a integração está em 2/2 e a suíte local em 38/38. |
| 1.7 (rascunho) | 26/11/2026 | Execução das tarefas 29.2 e 29.3 | Registra a cobertura confirmada, as 16 amostras e a integração 2/2 aprovada; S-16 comprova o cenário de empresa desconhecida com encurtador reconhecido sem gerar relatório. A suíte local passou em 38/38. |
| 1.6 (rascunho) | 26/11/2026 | Tarefas 29.2 e 29.3 | Associa os casos a S-01 a S-16 ou registra quando a amostra não se aplica; acrescenta S-16 fictícia para a empresa desconhecida com `bit.ly`; documenta a cobertura de CA-01 a CA-08 e RF/RNF de prioridade alta. |
| 1.5 (rascunho) | 26/11/2026 | Etapas 27.1 e 27.2 | Registra a verificação de camadas, o fluxo das 15 amostras (12 com hyperlink) pelo serviço com MongoDB real, 38/38 testes locais e integração 2/2. Gravação de arquivos, notificações visuais e validações manuais continuam separadas. |
| 1.4 (rascunho) | 26/11/2026 | Etapa 27.1 e regressão local | Registra a verificação de camadas, 38/38 testes locais e integração MongoDB 1/1 aprovados. A injeção ponta a ponta das amostras e as validações manuais continuam pendentes. |
| 1.3 (rascunho) | 25/11/2026 | Validação de DR-016 | Registra 38/38 testes locais, integração MongoDB 1/1 e teste fail-fast aprovado com causa preservada. |
| 1.2 (rascunho) | 25/11/2026 | Teste fail-fast DR-016 | Registra o erro explícito na inicialização contra MongoDB indisponível; FL-01 em runtime permanece distinta. |
| 1.1 (rascunho) | 25/11/2026 | Repetição manual de CT-12 | Registra captura, extração, enfileiramento e notificação confirmados pelo usuário; MongoDB estava restaurado, portanto não altera o status parcial da FL-01. |
| 1.0 (rascunho) | 25/11/2026 | Ensaio real parcial da FL-01 | Registra a parada/restauração do MongoDB; app foi visto ativo inicialmente, mas ausente numa verificação posterior, e não chegou mensagem para exercitar a consulta. |
| 0.9 (rascunho) | 25/11/2026 | Inspeções CT-17/CT-18 | Registra busca estática sem formatos conhecidos de segredo em arquivos versionados e os destinos explícitos de rede encontrados; credencial OAuth local não foi lida. |
| 0.8 (rascunho) | 25/11/2026 | Suíte automatizada e CT-14 | Registra 37/37 testes locais e integração MongoDB 1/1 aprovados; CT-14 cobre URL inválida junto a link válido divergente. FL-01 real, FL-02 e FL-03 seguem pendentes de intervenção controlada. |
| 0.7 (rascunho) | 25/11/2026 | Execução automatizada de CT-14 | Registra que URL malformada não impede a extração e análise do link válido divergente; mantém FL-01 real, FL-02 e FL-03 pendentes de intervenção controlada. |
| 0.6 (rascunho) | 25/11/2026 | Simulação de falha de consulta na FL-01 | Registra a continuidade sem falso alerta e o log da falha simulada; indisponibilidade real do MongoDB, FL-02 e FL-03 permanecem pendentes de intervenção controlada. |
| 0.5 (rascunho) | 25/11/2026 | Decisão e validação de FL-04 | Registra a aprovação de DR-014: falha de gravação sem notificação, com log seguro; teste local reforçado. FL-01 a FL-03 permanecem pendentes de intervenção humana. |
| 0.4 (rascunho) | 25/11/2026 | CT-12 manual Gmail e Etapa 28 | Registra o fluxo real confirmado pelo usuário, os testes locais de FL-05 e a divergência observada em FL-04 aberta na DR-014; FL-01 a FL-03 permanecem pendentes de intervenção humana. |
| 0.3 (rascunho) | 18/11/2026 | Resultados locais de CT-26/CT-27 e estado da captura IMAP | 32/32 testes locais passaram; verificados apenas os limites determinísticos de UID e labels, sem alegar teste de Gmail real. |
| 0.2 (rascunho) | 16/11/2026 | Resultado da suíte local, CT-20 e integração MongoDB | Registrados após o commit prévio dos resultados esperados; 22 de 22 testes locais e 1 de 1 teste de integração passaram. Execução OAuth interativa pendente. |
| 0.1 (rascunho) | 16/11/2026 | Estrutura inicial, catálogo de resultados esperados e matrizes preliminares | Tarefa 29.1. Resultados esperados preparados antes da execução; commit `d8353b5`. |
