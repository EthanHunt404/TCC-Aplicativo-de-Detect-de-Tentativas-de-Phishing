# Plano de Ação — Fase 5 (Integração e Verificação)

Aplicativo de Detecção de Tentativas de Phishing por Correio Eletrônico — Etapas 26 a 32 do Roteiro de Execução

> Marco de entrega: **E4 — Testes e documentação (Aula 14)**. Plano para o agente codificador, escrito para ser executado sem ambiguidade. Hierarquia de referência em caso de dúvida: **Termo de Referência (v1.2) > Documento de Requisitos (v1.2) > Documento de Arquitetura > ADR > Padrão de Codificação**. O Roteiro de Execução define a ordem; este plano define o que fazer em cada etapa.

---

## 1. Objetivo e saída da fase

Comprovar que o aplicativo entregue na E3 cumpre os critérios de aceitação CA-01 a CA-08 do Termo de Referência, e deixar a documentação consistente com o produto.

Ao final da fase devem existir:

| Saída | Etapa | Arquivo |
|---|---|---|
| Contrato de integração | 26 | `contrato_de_integracao.md` |
| Registro do fluxo ponta a ponta e das falhas testadas | 27 e 28 | seções do Plano e Resultados de Testes |
| Plano e Resultados de Testes (casos, execuções, defeitos) | 29 a 31 | `plano_e_resultados_de_testes.md` |
| Manual de Instalação e Uso | 32 | `manual_de_instalacao_e_uso.md` |
| Os cinco documentos da documentação técnica consistentes com o produto | 32 | ver seção 5, Etapa 32 |

A Fase 5 **não** acrescenta funcionalidades. Código só muda para corrigir defeito (Etapa 31) ou para tornar algo testável sem alterar comportamento.

---

## 2. Regras para o agente

| Nº | Regra |
|---|---|
| R-01 | Não implementar nada fora do escopo incluído do TR (seção 3.2). Não tocar no escopo excluído (seção 3.3). |
| R-02 | **Resultado esperado é escrito antes da execução.** O plano de testes com os resultados esperados é commitado antes de qualquer execução; os resultados obtidos entram em commit posterior. |
| R-03 | Toda bateria inclui casos de entrada inválida, não só de sucesso. |
| R-04 | Defeito só é encerrado após **reexecução** do caso que o revelou, mais a suíte completa (DoD: sem regressão). |
| R-05 | Dados de teste usam **somente empresas e domínios fictícios**. A única exceção são os 20 domínios reais de encurtadores da tarefa 25.2 (DR-002, alternativa A). Nenhum caso pode introduzir empresa ou domínio empresarial real. |
| R-06 | Nenhuma credencial, senha, client secret ou token OAuth2 em código, em documento, em log ou em commit (Padrão, seção 5; DoD). Nunca registrar o conteúdo de e-mails reais nos documentos de teste. |
| R-07 | O agente só edita os documentos que esta fase produz (`contrato_de_integracao.md`, `plano_e_resultados_de_testes.md`, `manual_de_instalacao_e_uso.md`). Qualquer mudança no TR, no Documento de Requisitos, no Documento de Arquitetura, nas ADRs ou no Padrão de Codificação é **solicitada** em `DocRequests.md` (próximo número livre, a partir de DR-004) e só é aplicada após aprovação explícita do Ethan. |
| R-08 | Divergência entre documento e código: o agente **não decide qual dos dois está certo**. Registra um DocRequest com a divergência e as duas alternativas (corrigir o código ou corrigir o documento), recomenda uma e segue com o restante. |
| R-09 | Commits pequenos, um por incremento verificável, com mensagem descritiva (Padrão, seção 4). Arquivos já modificados, removidos ou não rastreados antes do início da fase **não entram** nos commits desta fase (mesma regra do DR-001). |
| R-10 | Tarefas marcadas **[Humano]** dependem de conta, de máquina ou de decisão do Ethan. O agente prepara tudo o que puder, entrega as instruções por escrito e **para** nesse ponto; não simula o resultado. |
| R-11 | Todo corte de escopo ou atraso vai para o controle de alterações do TR (seção 7), via DocRequest, com razão e impacto. Corte silencioso não existe. |

---

## 3. DocRequests herdadas da Fase 4

Estado recebido em `DocRequests.md`. O efeito de cada uma sobre esta fase:

| DR | Decisão | Efeito na Fase 5 |
|---|---|---|
| DR-001 | Fase 4 usou a branch `feature/fase-4` (exceção ao Padrão, seção 4, que prevê uma branch por funcionalidade). | A exceção foi limitada à Fase 4. Ver tarefa 5.0 para a branch desta fase. |
| DR-002 | Alternativa A aprovada: 20 domínios reais de encurtadores no seed; todo o resto fictício. Execução do seed reservada à tarefa humana 25.5. | Os casos de encurtamento usam apenas esses 20 domínios. O seed precisa ter sido executado (pré-condição, seção 4). |
| DR-003 | Mensagem cuja empresa não é identificada no banco é **ignorada por completo**, mesmo com hyperlinks ou encurtadores. A identificação da empresa antecede todas as verificações. Amostra S-11 deve ser ignorada. | Gera casos de teste próprios (CT-07 e CT-08). O comportamento aprovado é o esperado; não reabrir a discussão. |

**Propagação do DR-003 (concluída em 16/11/2026):** Documento de Requisitos v1.3 (RF-11 e F-04), Documento de Arquitetura (§2.2, §2.3.3/2.3.4, §2.4, §3.1.1, §3.5 e §4) e ADR 0007 já refletem a decisão. O agente deve apenas conferir o código contra esses textos (tarefa 32.3).

---

## 4. Pré-condições (E3 concluída)

Antes da tarefa 26.1, o agente confirma cada item. Item faltando = parar e avisar o Ethan; não improvisar.

- [ ] Aplicativo compila e executa (Windows, .NET 10) a partir de um clone limpo da branch da Fase 4.
- [ ] Estrutura de pastas reflete as camadas (`/Domain`, `/Application`, `/Infrastructure`, `/Presentation`) e `Domain` não referencia as demais.
- [ ] Seed do MongoDB executado (tarefa humana 25.5) e as três coleções existem: Registro de domínios de encurtamento, Index de empresas, Templates de empresa.
- [ ] Base de validação com amostras (S-xx) disponível, incluindo S-11.
- [ ] Suíte de testes existente da Fase 4 passa integralmente. Anotar o número de testes: é a linha de base contra regressão.
- [ ] Conta de e-mail de teste e OAuth2 configurados (tarefa **[Humano]**; sem isso, só as tarefas 27.4 em diante ficam bloqueadas).

---

## 5. Etapas

### Tarefa 5.0 — Branch da fase

- **[Humano]** Decidir a branch da Fase 5. Recomendação: seguir o precedente do DR-001 e usar `feature/fase-5`, com commits por incremento verificável. Se aprovado, o agente registra o DR-004 (ou seguinte) estendendo a exceção do Padrão, seção 4, à Fase 5, sem alterar requisitos, arquitetura ou produto.
- **[Agente]** Enquanto não houver resposta, trabalhar somente em leitura (tarefas 26.1 e 29.1 podem ser rascunhadas sem commit).

### Tarefa 5.1 — Propagar o DR-003 à documentação

- **Concluída** (Requisitos v1.3, Arquitetura e ADR 0007 atualizados). Nenhuma ação do agente.

---

### Etapa 26 — Escrever e versionar o contrato de integração

**Entrada:** Etapas 24 e 25 (Fase 4). **Saída:** `contrato_de_integracao.md`. **Aula:** 12.

Nesta PoC não existe protocolo entre dois dispositivos. As "pontas" a integrar são as fronteiras entre camadas e entre a aplicação e os serviços externos. O contrato descreve **o que o código faz hoje**, não o que se gostaria que fizesse.

| Tarefa | Conteúdo |
|---|---|
| 26.1 | Ler o código e documentar a fronteira **Capturador → `EmailAnalist`**: campos de `ConteudoRelevante`, tipo de cada um, quando é entregue (só com ao menos um hyperlink) e regras aplicadas pelo `Capturador` (ex.: como o hyperlink é extraído, se só `http`/`https`, normalização do endereço do remetente). |
| 26.2 | Documentar a fronteira **`IConsulta` → `MongoDBInterface`**: nome de cada coleção, campos e tipo de cada documento (conferir com Documento de Arquitetura §3.2 a §3.4), a chave de consulta do template (`company`), e o que cada método retorna quando não encontra nada. |
| 26.3 | Documentar a fronteira **resultado da análise → Presentation**: quando o `RelatorioInconsistencias` existe, o que a notificação nativa contém, e o **formato do arquivo `.txt`** (pasta `Phishing Reports`, regra de nome do arquivo, codificação, campos e ordem). |
| 26.4 | Documentar as **regras de validação** na entrada de cada fronteira (campos nulos ou vazios, URL malformada, domínio em maiúsculas) e o comportamento de cada uma. |
| 26.5 | Tabela final "Contrato × código": para cada item, o arquivo e a classe onde ele é implementado. |
| 26.6 | Divergência encontrada entre contrato real e Documento de Arquitetura → DocRequest (R-08). |

Formato: igual aos demais documentos (cabeçalho, seções numeradas, tabelas, "Controle de Versão do Documento" no fim, versão 1.0). Documento curto: o objetivo é ser consultável, não volumoso.

**Pronto quando:** cada campo de `ConteudoRelevante` e de cada coleção tem tipo e regra declarados, e o formato do `.txt` permite a outra pessoa escrever um relatório válido sem ler o código.

---

### Etapa 27 — Integrar ponta a ponta, sem contornar camadas

**Entrada:** Etapas 22 e 26. **Saída:** fluxo completo funcionando, da caixa de entrada até a notificação e o relatório. **Aula:** 12.

| Tarefa | Conteúdo |
|---|---|
| 27.1 | **[Agente]** Verificar que nenhuma camada é contornada: `Domain` sem referência às demais; `Application` sem referência a `Infrastructure` ou `Presentation`; e, em `Presentation`, referências a `Infrastructure` somente no `Program` como raiz de composição, sem referências ao MailKit (o modo de injeção local pode carregar `.eml` com MimeKit, conforme P-14). Registrar o resultado (comando ou inspeção usada e saída). Violação = defeito de severidade alta. |
| 27.2 | **[Agente]** Executar o fluxo completo **sem** e-mail real: injetar as amostras S-xx através de `Application`, com `MongoDBInterface` real e o MongoDB local do seed. Conferir notificações e relatórios; S-11 deve ser ignorada. |
| 27.3 | **[Humano]** Com a conta de teste e a autorização OAuth2 configuradas, enviar à própria conta uma mensagem sintética suspeita: mencionar `BancoExemplo` no corpo e incluir um hyperlink fictício `https://bancoexemplo.invalid/login`. Enviar pela conta autorizada, sem falsificar o remetente e sem clicar no link. |
| 27.4 | **[Agente + Humano]** Com o aplicativo na bandeja, confirmar para essa mensagem o fluxo real: chegada → captura IMAP/OAuth2 → análise → notificação → `.txt` em `Phishing Reports`. A cobertura de mensagem legítima no fluxo completo é a injeção local de S-01 (27.2) e o teste automatizado CT-06; não se envia S-01 por Gmail, pois o remetente Gmail real não corresponde ao domínio empresarial fictício. Registrar os resultados observados. |

**Pronto quando:** uma mensagem suspeita percorre o fluxo Gmail/IMAP real e é confirmada pelo humano; uma mensagem legítima percorre análise, persistência e notificação no fluxo local de injeção/automatizado; e as verificações de camada (27.1) estão registradas. Nenhum remetente é falsificado.

---

### Etapa 28 — Provocar e tratar as falhas previsíveis

**Entrada:** Etapa 27. **Saída:** registro do comportamento observado em cada falha testada. **Aula:** 12.

A regra funcional explícita é RF-03: sem autorização válida, nada é analisado. As demais condições seguem as premissas de DR-017: MongoDB disponível e conectividade de rede mantida. O aplicativo não precisa se recuperar de indisponibilidade do MongoDB em runtime, interrupção de rede ou revogação externa do consentimento OAuth. O fail-fast na inicialização de DR-016 permanece implementado como proteção diagnóstica. Logout local permanece suportado e é distinto de revogação externa.

| Condição | Procedimento / premissa | Resultado esperado e escopo |
|---|---|---|
| FL-01 — MongoDB | MongoDB é pré-condição operacional. O teste `MongoDBInterface_LancaErroExplicitoQuandoServidorEstaIndisponivel` verifica a proteção fail-fast na inicialização (DR-016). | O fail-fast permanece como proteção; não é exigida recuperação de queda do MongoDB em runtime nem ensaio real de indisponibilidade. A simulação automatizada existente é evidência adicional, não critério operacional de continuidade. |
| FL-02 — rede interrompida | Conectividade de rede é pré-condição; não provocar interrupção controlada (DR-017). | Recuperação de queda de rede não é responsabilidade exigida nem critério desta PoC. A lógica de reconexão existente pode permanecer sem constituir garantia testada. |
| FL-03 — autorização externa / logout local | Revogação pelo provedor está fora do escopo de tratamento. O usuário pode usar **Sair da conta** para encerrar a sessão local. | O logout local para o monitoramento e remove o token local, exigindo nova autorização local. Não revoga nem detecta revogação externa do consentimento Google. |
| FL-04 | Simular falha de gravação no relatório. | Falha registrada em log; não notificar quando não há relatório criado (DR-014). |
| FL-05 | Entregar mensagem sem corpo, só com anexo, ou com HTML malformado. | Mensagem ignorada ou tratada sem exceção não capturada. |

Para cada falha dentro do escopo de DR-017, registrar procedimento e resultado. O que **não** atender vira defeito (Etapa 30) e segue a classificação da seção 7. Comportamento diferente do esperado, sem ser defeito, vira DocRequest e não código novo.

**Pronto quando:** o fail-fast de inicialização, o logout local, FL-04 e FL-05 têm resultado registrado; recuperação de queda MongoDB em runtime, de rede e revogação externa OAuth estão anotadas como responsabilidades fora do escopo por DR-017.

---

### Etapa 29 — Derivar um caso de teste para cada critério de aceitação

**Entrada:** Etapa 8 (Documento de Requisitos, seção 8). **Saída:** casos com pré-condição e resultado esperado escritos antes da execução. **Aula:** 13.

| Tarefa | Conteúdo |
|---|---|
| 29.1 | Criar `plano_e_resultados_de_testes.md` com: (1) objetivo e escopo do teste; (2) ambiente (versões, conta de teste fictícia ou de teste, MongoDB local, nome da suíte); (3) catálogo de casos; (4) matriz CA × caso e RF/RNF × caso; (5) seções vazias de execução e defeitos. |
| 29.2 | Transcrever o catálogo da **seção 6 deste plano** para o documento, preenchendo a coluna **Amostra** com a amostra S-xx correspondente da base de validação. Se nenhuma amostra cobrir o caso, criar uma amostra **fictícia** nova e registrá-la (R-05). |
| 29.3 | Garantir cobertura: **todo CA** e **todo RF/RNF de prioridade alta** (RF-01 a RF-10, RNF-01 a RNF-04, conforme Documento de Arquitetura, seção 4) tem ao menos um caso. Lacuna = incluir caso. |
| 29.4 | Commitar o documento **antes** de executar qualquer caso (R-02). A mensagem do commit deve dizer que contém só resultados esperados. |

Regra de escrita: o resultado esperado é derivado do TR e do Documento de Requisitos, **nunca** do que o código faz. Se o esperado não puder ser derivado deles, o agente abre DocRequest em vez de inventar.

---

### Etapa 30 — Executar a bateria e registrar os defeitos

**Entrada:** Etapa 29. **Saída:** resultado obtido em cada caso e defeitos com passos de reprodução. **Aula:** 13.

| Tarefa | Conteúdo |
|---|---|
| 30.1 | **[Agente]** Casos de tipo *Automatizado*: implementar na suíte xUnit existente (classe estática de testes, `[Fact]` estáticos) e executar. Casos de entrada do `EmailAnalist` usam `IConsulta` em memória; casos de integração usam o MongoDB local do seed. |
| 30.2 | **[Agente]** Casos de tipo *Inspeção*: executar o procedimento descrito (busca por segredos, referências de rede, configuração do MongoDB) e colar o comando e o resultado. |
| 30.3 | **[Agente + Humano]** Casos de tipo *Manual* (fluxo real com conta de teste): o agente conduz o que puder; o Ethan executa e confirma o que depender da conta. |
| 30.4 | **[Agente]** Preencher "Resultado obtido" e "Status" (Passou / Falhou) para cada caso, **sem alterar o esperado**. Se o esperado estava errado, isso é um erro do plano: corrigir em commit separado, explicando, e reexecutar. |
| 30.5 | **[Agente]** Para cada falha, abrir um defeito (`DEF-NN`) com: caso, severidade (seção 7), passos de reprodução, esperado, obtido, estado. |
| 30.6 | **[Agente]** Medir o tempo (CT-15 e CT-16): 30 mensagens com hyperlink, do evento de recebimento até o fim da notificação e da gravação do relatório. Registrar mínimo, mediana e máximo, e a quantidade de documentos em cada coleção no momento da medição. |
| 30.7 | O CT-19 (instalação por terceiro, CA-08) **não é executado nesta fase**: fica com status "Pendente — Etapa 33". |

---

### Etapa 31 — Corrigir os impeditivos e altos e reexecutar

**Entrada:** Etapa 30. **Saída:** defeitos verificados por reexecução, não apenas corrigidos. **Aula:** 13.

| Tarefa | Conteúdo |
|---|---|
| 31.1 | Corrigir **todo** defeito Impeditivo e Alto, um commit por defeito, citando `DEF-NN` na mensagem. |
| 31.2 | Reexecutar o caso que o revelou e **a suíte completa** (DoD, sem regressão). Número de testes deve ser ≥ à linha de base. |
| 31.3 | Marcar o defeito como "Verificado" somente com o resultado da reexecução registrado (data e resultado). |
| 31.4 | Defeitos Médio e Baixo: se sobrar tempo, corrigir; se não, manter abertos na seção "Limitações conhecidas" do plano de testes, com impacto descrito. |
| 31.5 | Correção que exigir mudar contrato, camada ou requisito **não é feita pelo agente**: vira DocRequest (R-07, R-08) e o Ethan decide. |

---

### Etapa 32 — Consolidar os cinco documentos da documentação técnica

**Entrada:** Etapas 6, 19, 25 e 31. **Saída:** documentação completa e consistente com o produto entregue. **Aula:** 13.

Os cinco documentos desta consolidação (alinhados aos produtos do TR, seção 4):

| Nº | Documento | Responsável pela edição |
|---|---|---|
| 1 | Termo de Referência | Ethan (via DocRequest) |
| 2 | Documento de Requisitos | Ethan (via DocRequest) |
| 3 | Documento de Arquitetura (com as ADRs) | Ethan (via DocRequest) |
| 4 | Plano e Resultados de Testes | Agente |
| 5 | Manual de Instalação e Uso | Agente |

| Tarefa | Conteúdo |
|---|---|
| 32.1 | **[Agente]** Escrever `manual_de_instalacao_e_uso.md` a partir do que o produto realmente exige: sistema operacional e versão do .NET, instalação e inicialização do MongoDB local, execução do seed, criação das credenciais OAuth2 e **onde** o segredo é configurado (sem valores), instalação/execução do aplicativo, o ícone da bandeja, onde ficam os relatórios (`Documentos\Phishing Reports`), como encerrar, e solução dos problemas encontrados nas falhas FL-01 a FL-05. Cada passo é um comando ou ação concreta, com o resultado esperado ao lado. |
| 32.2 | **[Agente]** Seguir o próprio manual, passo a passo, em um perfil de usuário limpo (ou máquina virtual, se existir). Todo passo que não funcionar, ou que dependa de algo não escrito, é corrigido no manual. |
| 32.3 | **[Agente]** Conferir cada um dos cinco documentos contra o produto final: versões citadas, nomes de classes, nomes de coleções, volumes, ordem do algoritmo (inclusive o DR-003), formato do relatório. |
| 32.4 | **[Agente]** Listar toda divergência em um único DocRequest (DR-xxx) por documento, com a frase atual, a frase proposta e o motivo. Não editar os documentos 1 a 3. |
| 32.5 | **[Humano]** Aprovar e aplicar as alterações, atualizando o "Controle de Versão do Documento" de cada um. |

**Pronto quando:** o manual foi seguido do zero pelo próprio agente e os DocRequests de consistência foram aprovados ou recusados pelo Ethan.

---

## 6. Catálogo de casos de teste (resultados esperados)

Esperados derivados do TR (seção 5) e do Documento de Requisitos (seções 5, 6 e 8). Coluna *Tipo*: **A** = automatizado, **M** = manual com conta de teste, **I** = inspeção.

| ID | CA / Requisito | Pré-condição | Entrada | Resultado esperado | Tipo |
|---|---|---|---|---|---|
| CT-01 | CA-01, RF-05 | Autorização válida; empresa fictícia no banco | Mensagem com hyperlink | A mensagem é identificada como contendo hyperlink e é encaminhada à análise. | A, M |
| CT-02 | CA-02, CA-03, CA-04, RF-07(b), RF-08 a RF-11 | Idem | Mensagem da empresa fictícia com hyperlink para domínio **não oficial** | Marcada como suspeita; notificação nativa emitida; relatório `.txt` gerado em `Phishing Reports` descrevendo a inconsistência de domínio. | A, M |
| CT-03 | CA-02, RF-07(a) | Idem; domínio de encurtador entre os 20 do seed | Mensagem da empresa fictícia com link de encurtador conhecido | Suspeita; relatório cita encurtamento. | A |
| CT-04 | CA-02, RF-07(c) | Idem | Hyperlinks oficiais, **remetente** com domínio não oficial | Suspeita; relatório cita o endereço do remetente. | A |
| CT-05 | CA-05, RF-06 | Idem | Mensagem legítima **sem** hyperlink | Ignorada: sem análise, sem notificação, sem relatório. | A, M |
| CT-06 | RF-07, RF-08 | Empresa fictícia registrada no Mongo local | S-01 injetada localmente: empresa conhecida, hyperlink oficial e remetente fictício oficial | **Não** suspeita: sem notificação, sem relatório. Este caso é automatizado/local; não enviar por Gmail real, cujo remetente não pode representar o domínio fictício sem falsificação. | A |
| CT-07 | DR-003, RF-11 | Nenhuma empresa da mensagem existe no banco | Amostra S-11: hyperlinks e encurtador conhecido, empresa desconhecida | Ignorada por completo: sem verificação, sem notificação, sem relatório. | A, M |
| CT-08 | DR-003 | Idem CT-07 | Mensagem de empresa desconhecida, **só** com link oficial-aparente (domínio qualquer) | Ignorada por completo, como CT-07. | A |
| CT-09 | RF-07 | Empresa fictícia no banco | Vários hyperlinks, só um com domínio divergente | Suspeita; relatório lista o hyperlink divergente. | A |
| CT-10 | RF-07 | Idem | Domínio oficial escrito em **maiúsculas/minúsculas mistas** | Não é inconsistência: a comparação ignora a caixa. | A |
| CT-11 | CA-06, RF-03, RF-02 | **Sem** autorização OAuth2 válida configurada | Qualquer mensagem na caixa | Nenhuma mensagem é analisada: sem notificação, sem relatório. | M |
| CT-12 | RF-01, RF-04 | Autorização válida; aplicativo em bandeja | Mensagem recebida na conta de teste sem interação do usuário | Mensagem capturada e analisada em segundo plano. | M |
| CT-13 | Entrada inválida | Idem CT-01 | Mensagem de corpo vazio | Ignorada, sem exceção não tratada. | A |
| CT-14 | Entrada inválida | Idem | Hyperlink malformado (ex.: `http://`) junto com um link divergente válido | O aplicativo não encerra; o link válido é analisado e a mensagem é marcada. | A |
| CT-15 | CA-07, RNF-01 | Base com o volume do seed | 30 mensagens com hyperlink | Máximo ≤ 10 s por mensagem, do recebimento ao fim da notificação e do relatório. | M |
| CT-16 | RNF-01 (volume) | Base no volume estimado (200 encurtadores, 5.000 empresas, 5.000 templates), carregada por gerador **fictício e só de teste**, sem alterar o seed | 30 mensagens com hyperlink | Máximo ≤ 10 s. Se o seed já tiver esse volume, o caso se funde ao CT-15. | M |
| CT-17 | RF-02, RNF-02 | — | Inspeção do código, configuração e logs | Nenhuma senha é solicitada, armazenada ou registrada; busca por segredos hardcoded sem ocorrências (DoD). | I |
| CT-18 | RNF-03, RNF-04 | — | Inspeção das conexões de rede no código e na configuração | Só há conexão IMAP/OAuth2 com o provedor e conexão com o MongoDB em `localhost`; nenhum conteúdo de e-mail vai a outro destino. | I |
| CT-19 | CA-08, RNF-06 | Máquina limpa; pessoa externa ao desenvolvimento | Manual de Instalação e Uso, sem ajuda | Instalação concluída seguindo só o manual. **Executado na Etapa 33 (Fase 6).** | M |

Matriz de cobertura (para o documento de testes): CA-01 → CT-01; CA-02 → CT-02, 03, 04; CA-03 → CT-02; CA-04 → CT-02; CA-05 → CT-05; CA-06 → CT-11; CA-07 → CT-15, 16; CA-08 → CT-19.

---

## 7. Classificação de defeitos

| Severidade | Definição | Tratamento |
|---|---|---|
| Impeditivo | O fluxo principal não funciona, ou viola CA, RNF-02 ou RNF-03. | Corrigir e reverificar (Etapa 31). |
| Alto | Um CA ou RF de prioridade alta falha em algum caso, ou há violação de camada. | Corrigir e reverificar (Etapa 31). |
| Médio | Comportamento incorreto fora dos CA, com contorno possível. | Corrigir se houver tempo; senão, "Limitações conhecidas". |
| Baixo | Mensagem, formatação ou texto sem efeito funcional. | Idem. |

---

## 8. Cronograma e corte de escopo

Referência do Roteiro (contagem regressiva a partir da Aula 14). Se estiver atrasado em relação à coluna, **corta-se escopo, não se acelera**.

| Faltando | Precisa estar pronto | Se não estiver |
|---|---|---|
| 3 aulas | Aplicativo funcionando e seed executado (E3) | Voltar à Fase 4 pelo mínimo demonstrável. |
| 2 aulas | Etapa 27 concluída (fluxo ponta a ponta) | Demonstrar partes isoladas e declarar a limitação. |
| 1 aula | Bateria executada e documentação consolidada (E4) | Priorizar CT-01 a CT-07, CT-11, CT-15 e o manual. |
| 0 | Produto empacotado e instalação validada | — |

Ordem de corte dos casos, se necessário: CT-16 (volume) → CT-10 → CT-13/14 → FL-04 → FL-05. **Nunca** cortar CT-11 (CA-06), CT-15 (CA-07) nem CT-19 (CA-08). Todo corte é registrado conforme R-11.

---

## 9. Verificação antes da E4

- [ ] Existe ao menos um caso de teste para cada critério de aceitação (CA-01 a CA-08).
- [ ] A bateria inclui entradas inválidas (CT-13, CT-14, FL-04 e FL-05), o fail-fast de inicialização da FL-01, logout local conforme DR-017 e o caso DR-003 (CT-07); recuperação de quedas do MongoDB/rede e revogação externa OAuth estão explicitamente fora do escopo de tratamento desta PoC.
- [ ] O plano com os resultados esperados foi commitado **antes** dos resultados obtidos (R-02).
- [ ] Todo defeito Impeditivo e Alto foi corrigido e **reverificado por reexecução**, com a suíte completa sem regressão.
- [ ] O tempo por mensagem foi medido, com máximo registrado, e a quantidade de documentos de cada coleção está anotada.
- [ ] `contrato_de_integracao.md` descreve o código real.
- [ ] Os cinco documentos estão consistentes com o produto (DocRequests aprovados e aplicados, ou recusados com a razão).
- [ ] O manual foi seguido do zero pelo próprio agente e o CT-19 está marcado "Pendente — Etapa 33".
- [ ] Nenhum segredo, token ou conteúdo de e-mail real em commits, logs ou documentos.

---

## 10. Pendências e decisões humanas

| Nº | Item | Quem | Recomendação |
|---|---|---|---|
| P-01 | **Resolvida:** branch `feature/fase-5` aprovada e registrada em DR-005; tarefa 5.0 concluída. | — | — |
| P-02 | Aplicar no Word as alterações do Documento de Requisitos v1.3. | Ethan | Ver `Documento_de_Requisitos.md` (RF-11, F-04, seção 1 e controle de versão). |
| P-03 | Conta de teste e OAuth2 configurados para as tarefas 27.3 e 27.4 e os casos manuais. | Ethan | Preparar antes da Etapa 27 para não bloquear a fase. |
| P-04 | Pessoa externa para o CT-19 (Etapa 33). | Ethan | Combinar agora, para ocorrer logo após a Aula 13. |
| P-05 | Se o seed tem menos documentos que o volume estimado (CT-16). | Agente (informa) | Gerar volume só no ambiente de teste; não alterar o seed. |

---

## Controle de Versão do Documento

| Versão | Data | Item alterado | Razão e impacto |
|---|---|---|---|
| 1.4 | 26/11/2026 | Etapa 28 — esclarecimento DR-017 | Disponibilidade MongoDB/rede e revogação OAuth externa são premissas/condições fora do tratamento exigido. Preserva fail-fast DR-016 e logout local, sem alegar recuperação de quedas ou revogação no Google. |
| 1.3 | 26/11/2026 | Etapa 28 — escopo de FL-01 a FL-03 | DR-017 aprovada: MongoDB disponível em runtime é premissa; FL-02 não será provocada; FL-03 verifica logout e remoção do token local, sem alegar revogação no Google. Mantém DR-016 para falha na inicialização. |
| 1.2 | 25/11/2026 | FL-04 | DR-014 aprovada (alternativa B): registra falha de gravação em log e não notifica quando não há relatório criado. |
| 1.1 | 25/11/2026 | Etapa 27, CT-06 e P-01 | DR-013 aprovada (alternativa A): fluxo Gmail real cobre mensagem suspeita com remetente legítimo; mensagem legítima é coberta localmente/automaticamente. Não exige remetente falsificado nem altera produto ou requisitos. |
| 1.0 | 16/11/2026 | Emissão inicial | Plano de ação da Fase 5 (Etapas 26 a 32 do Roteiro), incorporando as DocRequests DR-001 a DR-003 herdadas da Fase 4. Sem impacto em requisitos, arquitetura ou escopo. |
