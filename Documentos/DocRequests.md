# DocRequests

## DR-001 — Branch por fase na Fase 4

- **Origem:** instrução explícita do usuário nesta conversa.
- **Regra vigente:** o plano da Fase 4, regra R-09, e o Padrão de Codificação, seção 4, definem uma branch por funcionalidade (`feature/f-XX-nome-curto`) e commits pequenos por incremento funcional verificável.
- **Solicitação:** para manter um histórico próprio da fase, usar a branch `feature/fase-4` e registrar commits periódicos dos incrementos concluídos nesta fase.
- **Impacto:** exceção limitada ao fluxo de versionamento da Fase 4. Não altera requisitos, arquitetura, escopo funcional ou comportamento do produto.
- **Tratamento de alterações preexistentes:** arquivos já modificados, removidos ou não rastreados antes do trabalho nesta fase não serão incluídos nos commits desta solicitação.

## DR-003 — Ignorar mensagens de empresas não identificadas

- **Origem:** decisão explícita do usuário em 12/11/2026 sobre o comportamento da amostra S-11.
- **Regra aprovada:** quando nenhuma empresa da mensagem for identificada no banco, ignorar a mensagem por completo, mesmo que contenha hyperlinks ou links de encurtadores conhecidos.
- **Motivo:** sem uma empresa conhecida não há base segura para comparar remetente e links, e analisá-los poderia gerar falso positivo.
- **Impacto documental:** a decisão especifica a Pendência 3 da seção 9 e restringe a opção A recomendada, que permitia alertas independentes por encurtamento. A Etapa 22 também proibia alterar `EmailAnalist`; essa regra foi ajustada para permitir implementar a decisão sem mudar `IConsulta`, contratos ou camadas arquiteturais. A documentação de arquitetura foi alinhada ao comportamento aprovado.
- **Impacto funcional:** a identificação da empresa passa a anteceder todas as verificações; nenhuma verificação ou relatório é produzido para empresa não identificada. A amostra S-11 deve ser ignorada.
- **Estado:** aprovado pelo usuário em 12/11/2026; plano, arquitetura e testes atualizados para refletir a decisão.

## DR-002 — Conflito entre domínios de encurtadores reais e dados fictícios

- **Origem:** análise da Etapa 25 antes da tarefa 25.2.
- **Conflito:** a tarefa 25.2 exige cadastrar 20 domínios reais de serviços de encurtamento (`bit.ly`, `tinyurl.com` e outros); a regra 25.13 proíbe usar empresas ou domínios reais na base de validação.
- **Alternativa A:** autorizar uma exceção explícita à regra 25.13 apenas para os 20 domínios de encurtamento nomeados em 25.2; manter fictícios todos os domínios empresariais e sintéticos.
- **Alternativa B:** manter a proibição absoluta de domínios reais e revisar a lista da tarefa 25.2 para usar 20 domínios sintéticos.
- **Recomendação:** A, pois preserva os vetores exatos exigidos pela tarefa 25.2 e restringe domínios reais à coleção de encurtadores, sem introduzir empresas reais.
- **Decisão humana:** alternativa A aprovada em 12/11/2026.
- **Estado:** resolvido. A exceção aplica-se somente aos 20 domínios reais explicitamente listados em 25.2; nomes e domínios empresariais permanecem fictícios. O seed será criado, mas sua execução continua reservada à tarefa humana 25.5.

## DR-004 — Alinhamento da implementação com a arquitetura

- **Origem:** inspeção estática da implementação para a tarefa 26.1 da Fase 5 e esclarecimento explícito do usuário em 16/11/2026.
- **Documento afetado:** Documento de Arquitetura, §§1.5, 2.3.1 e 4 (RF-04), e §3.4.
- **Captura IMAP/OAuth2:** o código inspecionado ainda não contém `Capturador` nem monitoramento IMAP, mas o usuário confirmou que a documentação está correta e que a aplicação deve usar IMAP/OAuth2 para capturar mensagens. Portanto, não se solicita alteração documental; a implementação deve seguir a arquitetura. Nesta solicitação foi implementada somente a autorização OAuth2 acionada pelo menu; a captura IMAP ainda não foi implementada.
- **Domínios oficiais:** a arquitetura §3.4 define `official_domains` como uma lista e §2.3.6 determina comparação com os domínios oficiais registrados; `MongoDBInterface.ConsultarTemplateEmpresa` lê apenas o primeiro item da lista e `EmailAnalist` compara com uma única string.
  - **Alternativa A — corrigir o código:** preservar o contrato de lista e comparar remetente e hyperlinks com todos os domínios oficiais do template.
  - **Alternativa B — corrigir a documentação:** restringir o contrato arquitetural a um único domínio oficial efetivamente considerado.
  - **Recomendação:** A, pois mantém o modelo e a regra já declarados na arquitetura.
- **Impacto:** a captura IMAP ponta a ponta ainda não pode ser verificada; a divergência dos domínios oficiais pode classificar incorretamente mensagens quando templates possuem mais de um domínio oficial. Nenhum documento de arquitetura foi alterado.
- **Estado:** direção documental da captura esclarecida pelo usuário; implementação pendente. Divergência dos domínios oficiais aguardando decisão humana.

## DR-005 — Branch própria para a Fase 5

- **Origem:** autorização explícita do usuário em 16/11/2026.
- **Solicitação aprovada:** usar a branch `feature/fase-5` para os incrementos da Fase 5, seguindo o precedente da DR-001.
- **Impacto:** exceção de versionamento limitada à Fase 5; não altera requisitos, arquitetura, escopo funcional ou comportamento do produto. Arquivos modificados, removidos ou não rastreados antes do início da fase permanecem excluídos dos commits da Fase 5.
- **Estado:** branch `feature/fase-5` criada; resolvido.

## DR-006 — Seleção da conta Google no fluxo OAuth

- **Origem:** solicitação explícita do usuário em 16/11/2026 para abrir o fluxo padrão do Google no navegador e permitir escolher a conta Gmail, sem endereço previamente fixado.
- **Documento afetado:** `Documentos/contrato_de_integracao.md` e instruções de configuração OAuth.
- **Solicitação aprovada:** remover `email` como requisito da configuração, usar o seletor de conta (`select_account`) no fluxo interativo e manter o OAuth Client desktop do aplicativo como requisito técnico. Nenhum segredo do usuário deve ser solicitado ou armazenado.
- **Impacto:** a conta escolhida precisa estar autorizada pela tela de consentimento do aplicativo; enquanto o app estiver em modo de teste no Google Cloud, contas externas precisam ser cadastradas como test users. A seleção de conta não inicia captura IMAP.
- **Estado:** seletor de contas e configuração sem e-mail fixo implementados e documentados; autorização interativa real ainda depende de OAuth Client e teste manual.

## DR-007 — Diagnóstico de falhas na autorização OAuth

- **Origem:** relato do usuário em 16/11/2026 de erro genérico ao tentar autorizar a conta.
- **Documento afetado:** `Documentos/contrato_de_integracao.md` e plano/resultados de testes.
- **Solicitação aprovada:** exibir uma mensagem de falha legível com o tipo e a causa técnica, sem expor client ID, client secret ou tokens; impedir que exceções não previstas no handler assíncrono da bandeja virem erro genérico não tratado.
- **Impacto:** a autorização continua falhando quando há erro; a interface passa a fornecer detalhes acionáveis para diagnóstico, mantendo credenciais redigidas.
- **Estado:** diagnóstico com redação e tratamento da interface implementados; build passou e teste automatizado de redação passou. Autorização interativa precisa de validação manual com OAuth Client configurado.

## DR-008 — Cliques em notificações de autorização

- **Origem:** relato prioritário do usuário em 18/11/2026 de `System.InvalidOperationException: Não há relatório associado à notificação.` ao executar a autorização OAuth pelo menu da bandeja.
- **Documento afetado:** contrato de integração e plano/resultados de testes.
- **Solicitação aprovada:** corrigir o handler compartilhado de balões da bandeja para que clicar em uma notificação informativa de autorização não seja interpretado como clique para abrir um relatório inexistente nem interrompa o fluxo OAuth.
- **Impacto:** cliques em balões informativos são ignorados para abertura de relatório; notificações que realmente correspondam a relatório continuam abrindo o arquivo associado. O fluxo OAuth permanece responsável por abrir o navegador padrão, receber o callback local do Google e guardar a credencial consentida. Sem OAuth Client configurado, o Google não pode abrir um consentimento associado ao aplicativo; o usuário deve receber uma orientação explícita, não um retorno genérico.
- **Estado:** associação de balões e clique sem relatório corrigidos; orientação explícita para configuração local implementada. Build passou e 25/25 testes locais passaram em 18/11/2026; OAuth no navegador e clique real na bandeja ainda dependem de validação manual. O arquivo `oauth.local.json` estava ausente durante aquela validação.

## DR-009 — Cópia local da configuração OAuth no build

- **Origem:** necessidade de usar a credencial OAuth desktop fornecida pelo usuário em 18/11/2026 sem inserir segredos no repositório.
- **Documento afetado:** `Documentos/contrato_de_integracao.md`.
- **Solicitação aprovada:** copiar `oauth.local.json`, quando existir na pasta do projeto, para a saída do build; manter o arquivo ignorado pelo Git.
- **Impacto:** facilita a execução local do desenvolvedor; não configura por si só um instalador nem disponibiliza a credencial aos usuários finais.
- **Estado:** alteração no projeto e documentação implementadas; build e 25/25 testes locais passaram. Arquivo de credencial criado localmente e não versionado.

## DR-010 — Guia de instalação para usuários finais

- **Origem:** solicitação explícita do usuário em 18/11/2026.
- **Documento afetado:** novo guia de instalação e uso do aplicativo.
- **Solicitação aprovada:** elaborar o guia após a conclusão da montagem/integração do aplicativo, com instruções verificadas para instalar, configurar o acesso necessário e autorizar Gmail pelo navegador.
- **Impacto:** o guia deve refletir o processo real de distribuição e instalação final, não exigir que usuários finais configurem manualmente arquivos de desenvolvimento, e explicar eventuais requisitos do Google para consentimento.
- **Estado:** pendente até concluir e validar a montagem/distribuição do aplicativo.

## DR-011 — Retentativa de autorização e logout da conta Gmail

- **Origem:** solicitação explícita do usuário em 18/11/2026 após o consentimento ser recusado porque a conta não estava cadastrada como test user.
- **Documento afetado:** contrato de integração e plano/resultados de testes.
- **Solicitação aprovada:** garantir que qualquer falha/cancelamento deixe **Autorizar conta de e-mail** habilitado para nova tentativa; limitar o aplicativo a uma conta Gmail ativa; adicionar **Sair da conta** para remover a credencial local e exigir nova autorização.
- **Impacto:** a implementação usa uma única chave de token e logout local remove essa credencial. O logout deve cancelar e aguardar a sessão IMAP antes de apagar a credencial.
- **Estado:** regra de estado, restauração da única autorização ao iniciar, ação de logout, remoção seletiva do token e parada da captura antes do logout implementadas. A sessão com Gmail real ainda depende de teste manual.

## DR-012 — Limites do monitoramento de e-mail

- **Origem:** solicitação explícita do usuário em 18/11/2026 durante a definição do comportamento de monitoramento.
- **Documento afetado:** contrato de integração e plano/resultados de testes; a implementação do capturador IMAP deverá seguir estes limites.
- **Solicitação aprovada:** processar somente e-mails novos recebidos após o início do monitoramento, na caixa de entrada e fora da lixeira; não fazer leitura nem análise retroativa de mensagens já existentes.
- **Impacto:** ao iniciar o monitoramento, mensagens que já estavam na conta não podem ser enfileiradas ou analisadas. Mensagens na lixeira são excluídas mesmo se forem novas; a captura deve se limitar à caixa de entrada normal.
- **Estado:** capturador IMAP implementado para abrir somente Inbox, estabelecer marco UID inicial sem backfill, buscar labels antes do conteúdo e ignorar `\\Trash`. Testes locais de fronteira para UIDs/Trash passaram; integração com a conta Gmail e teste de usuário ainda pendentes.

## DR-013 — Conflito entre remetente fictício e teste manual Gmail legítimo

- **Origem:** análise da Etapa 27.3 da Fase 5 em 25/11/2026.
- **Documentos afetados:** `Documentos/plano_fase_5.md`, Etapa 27 e caso CT-06.
- **Conflito:** a Etapa 27 exige que uma mensagem suspeita e uma legítima percorram o fluxo real Gmail/IMAP. Entretanto, os domínios empresariais da base e das amostras são fictícios (R-05), enquanto o Gmail envia mensagens usando um remetente controlado/autorizado. O capturador analisa o `From` real recebido; enviar o corpo de S-01 pelo Gmail de teste não reproduz `avisos@bancoexemplo.com.br` e causa divergência de remetente. Falsificar remetente não é uma opção segura nem compatível com a regra de dados fictícios.
- **Alternativa A — aprovada:** manter dados e remetentes fictícios; validar o fluxo real Gmail/IMAP com uma mensagem suspeita enviada legitimamente pela conta de teste e validar o caso legítimo por testes automatizados e injeção local de `.eml`. Ajustar a condição de conclusão da Etapa 27 e o tipo de CT-06 para não exigir um remetente empresarial fictício numa entrega Gmail real.
- **Alternativa B — não escolhida:** manter a exigência atual e deixar a Etapa 27 bloqueada até existir método legítimo e compatível com R-05 para a mensagem oficial; não enviar remetente falsificado.
- **Impacto:** Etapa 27.3/27.4 prossegue com um caso suspeito no fluxo Gmail real; a mensagem legítima é coberta pelo teste local/automatizado. Nenhum dado empresarial real ou remetente falsificado é introduzido.
- **Decisão humana:** alternativa A aprovada pelo usuário em 25/11/2026.
- **Estado:** resolvido; Etapa 27 liberada segundo o escopo acima.

## DR-014 — Notificação quando a gravação do relatório falha (FL-04)

- **Origem:** execução da suíte local e análise do resultado da Etapa 28 em 25/11/2026.
- **Documentos afetados:** `Documentos/plano_fase_5.md`, FL-04; `Documentos/plano_e_resultados_de_testes.md`, resultado da FL-04.
- **Conflito:** o esperado original de FL-04 dizia que a notificação ainda seria emitida quando a pasta de relatórios não pudesse ser gravada. O fluxo implementado só chama o notificador depois que `IGravadorRelatorio.GravarAsync` retorna um caminho; a simulação de `IOException` confirma que não há notificação para relatório não criado. A simulação não alterou a pasta nem ACL reais.
- **Alternativa A:** emitir uma notificação informativa sem link de relatório quando a gravação falha.
- **Alternativa B — aprovada:** ajustar FL-04 para não notificar quando não há relatório; exigir que a aplicação continue e registre a falha em log, sem apresentar sucesso falso.
- **Decisão humana:** alternativa B aprovada pelo Ethan em 25/11/2026. A falha fica registrada em `%APPDATA%\PhishingDetector\logs\app.log`, com etapa, tempo e tipo da exceção; não registrar mensagem da exceção nem conteúdo do e-mail.
- **Impacto:** o esperado de FL-04 e os resultados de teste foram alinhados a esta decisão. Não há mudança funcional necessária no fluxo, que já não notifica após falha de gravação.
- **Estado:** resolvido; teste local reforçado para confirmar que a única notificação corresponde ao relatório gravado com sucesso.

## DR-016 — Falha explícita na inicialização sem MongoDB

- **Origem:** solicitação explícita do Ethan em 25/11/2026 durante a tentativa manual de FL-01.
- **Solicitação aprovada:** se o MongoDB não estiver disponível quando o aplicativo inicializar, interromper a inicialização com erro explícito após timeout curto, em vez de aguardar o timeout longo do driver ou iniciar sem a base necessária.
- **Escopo:** esta regra cobre somente a inicialização. Se o MongoDB cair após o início do app, permanece vigente o tratamento de falha de consulta previsto para FL-01: registrar a falha e não produzir relatório/notificação falsos.
- **Impacto documental:** atualizar contrato de integração e resultados de testes para registrar o fail-fast. Não altera o requisito da FL-01 para mensagens recebidas durante uma queda em tempo de execução.
- **Estado:** aprovado e implementado; teste automatizado contra porta local indisponível passou em 25/11/2026, verificando `InvalidOperationException` legível e causa de timeout/driver preservada.

## DR-015 — Marco de medição do prazo de relatório e notificação

- **Origem:** solicitação explícita do Ethan em 25/11/2026 após a confirmação do primeiro teste Gmail ponta a ponta.
- **Documentos afetados:** `Documentos/plano_fase_5.md`, CT-15/CT-16; `Documentos/plano_e_resultados_de_testes.md`, critérios e resultados de desempenho; possível alinhamento com RNF-01.
- **Solicitação:** relatório e notificação devem estar concluídos em até **5 segundos a partir do momento em que o e-mail fica disponível e indexado no serviço de correio eletrônico**.
- **Limite da medição existente:** o intervalo anterior — desde o envio/aceitação pelo remetente até o e-mail ficar disponível e indexado pelo serviço — **não foi medido** e não deve ser incluído nem alegado nos resultados atuais. A espera causada pela consulta IMAP periódica também precisa ser distinguida do processamento após a disponibilidade, sem presumir que o intervalo de polling prove o limite ponta a ponta.
- **Alternativa A — separar as métricas:** manter RNF-01 como métrica de processamento definida nos documentos normativos e adicionar um critério de até 5 segundos desde a disponibilidade/indexação até a conclusão de gravação e notificação, instrumentando os dois marcos.
- **Alternativa B — substituir a métrica:** substituir o limite atual de desempenho por esse novo limite de 5 segundos, desde que Ethan aprove a alteração nos documentos normativos.
- **Recomendação:** A, para preservar a métrica vigente e tornar explícito o novo compromisso, sem misturar latência de entrega do provedor, espera de polling e processamento.
- **Decisão de medição do Ethan (29/11/2026):** a métrica operacional da tarefa 30.6 é o intervalo entre a **captura da mensagem** pelo aplicativo e a **criação do relatório**. O timer foi implementado em `Application/MedidorDeLatencia.cs` e medido com 30 mensagens S-02, MongoDB real e gravação real: mínimo 2 ms, mediana 3,0 ms, máximo 18 ms (repetições: máximos 19 ms e 24 ms). A espera do polling IMAP (5 s) e o tempo de exibição do balão ficam fora desse intervalo; a parcela desde a disponibilidade/indexação no provedor até a captura não foi medida e não é alegada.
- **Estado:** decisão de medição registrada e executada. O limite de 10 s do RNF-01 permanece; o texto normativo de 5 s da DR-015 não foi incorporado como critério desta fase e continua dependendo de aprovação documental do Ethan.

## DR-017 — Premissas operacionais para as falhas FL-01 a FL-03

- **Origem:** decisão explícita do Ethan em 26/11/2026 durante a continuação da Etapa 28.
- **Documentos afetados:** `Documentos/plano_fase_5.md`, Etapa 28; `Documentos/plano_e_resultados_de_testes.md`, seção 6.
- **Decisão aprovada:** para esta PoC, disponibilidade do MongoDB e manutenção da conectividade de rede são premissas operacionais. O aplicativo não precisa recuperar-se de indisponibilidade do MongoDB durante a execução nem de interrupção de rede, e esses ensaios não são exigidos. Mantém-se o fail-fast na inicialização já aprovado e implementado em DR-016 como proteção diagnóstica, sem tratar disponibilidade contínua como critério de recuperação. Revogação externa do consentimento OAuth pelo provedor também não é responsabilidade exigida do aplicativo nem será ensaiada. O logout local continua sendo a ação suportada para encerrar o monitoramento e remover o token armazenado no dispositivo, exigindo nova autorização local antes de voltar a monitorar.
- **Limite importante:** logout remove a credencial/token local e encerra a sessão do aplicativo; não revoga nem detecta revogação do consentimento concedido ao app na conta Google. A eventual revogação no provedor é responsabilidade da gestão da conta Google e está fora do escopo de tratamento do aplicativo nesta PoC.
- **Impacto:** não exige alteração nem remoção do comportamento defensivo/reconexão já implementado; define como fora do escopo funcional a recuperação de queda do MongoDB em runtime, interrupção de rede e revogação externa OAuth. O logout local permanece uma funcionalidade distinta.
- **Decisão humana:** aprovada e esclarecida pelo Ethan em 26/11/2026.
- **Estado:** resolvido; registrar o resultado automatizado do logout local e não atribuir ao app recuperação de condições externas excluídas.

## DR-018 — Base de teste no produto entregável (Termo de Referência)

- **Origem:** tarefa 32.3/32.4 da Fase 5, conferência do Termo de Referência v1.2 contra o produto.
- **Documento afetado:** Termo de Referência, seção 4 (Produtos entregáveis), linha "Aplicativo executável".
- **Frase atual:** "Build executável do aplicativo contendo uma base de dados com padrões de teste incorporada."
- **Frase proposta:** "Build executável do aplicativo acompanhado do script `base/seed.mongo.js`, que carrega a base local de padrões de teste no MongoDB local; a base não é embarcada no binário."
- **Motivo:** a implementação usa MongoDB local como serviço separado (ADR 0002 e RNF-04) e a base é carregada pelo seed; o executável não contém a base. A redação atual pode sugerir um banco embarcado que não existe. Sem impacto em código, prazo ou escopo; alteração documental.
- **Estado:** aguardando aprovação do Ethan. Nenhum documento 1 a 3 foi editado.

## DR-019 — Portabilidade a outros provedores de e-mail (Documento de Requisitos)

- **Origem:** tarefa 32.3/32.4 da Fase 5, conferência do Documento de Requisitos v1.3 contra o produto.
- **Documento afetado:** Documento de Requisitos, seção 6, RNF-05.
- **Frase atual:** "O sistema deve funcionar de forma agnóstica ao provedor de e-mail, desde que este suporte IMAP com SSL/TLS (porta 993) e OAuth2 (ex.: Gmail, Microsoft 365/Outlook)."
- **Frase proposta:** "Nesta PoC, o sistema implementa Gmail via IMAP/SSL e OAuth2. A arquitetura mantém a porta aberta para outros provedores IMAP/OAuth2, mas Microsoft 365/Outlook não está implementado."
- **Motivo:** `CapturadorImap` usa `imap.gmail.com:993` e `GuardaOAuth2` usa as APIs do Google; não há implementação de Microsoft 365/Outlook. RNF-05 é de prioridade média e não integra a cobertura de prioridade alta da tarefa 29.3. Implementar Microsoft seria escopo novo, fora desta fase; recomenda-se ajustar o texto ou registrar a limitação. Sem impacto em código, prazo ou escopo.
- **Estado:** aguardando aprovação do Ethan. Nenhum documento 1 a 3 foi editado.

## DR-020 — Nomes de classes, encurtadores e provedor na Arquitetura/ADRs

- **Origem:** tarefa 32.3/32.4 da Fase 5, conferência do Documento de Arquitetura e das ADRs contra o produto.
- **Documento afetado:** Documento de Arquitetura, §§1.5, 2.3.4 e 4; ADR 0004.
- **Itens e propostas:**
  1. **§1.5 e §4 (RF-04):** onde se lê `Capturador`, propor `CapturadorImap`, nome da classe implementada em `Infrastructure/CapturadorImap.cs`.
  2. **§4 (RF-03):** onde se lê "Camada Infrastructure (guarda de OAuth2) — **ainda sem classe própria**", propor "Camada Infrastructure (`GuardaOAuth2`)", pois a classe existe em `Infrastructure/GuardaOAuth2.cs`.
  3. **§2.3.4:** onde se lê "A verificação considera os domínios registrados e os padrões de links encurtados associados a eles", propor "A verificação identifica o host do hyperlink contra os domínios registrados; os padrões associados são mantidos no registro e usados apenas como informação da inconsistência". O código (`MongoDBInterface.ConsultarDominiosEncurtamento`) compara o host com os domínios carregados e devolve os patterns; `EmailAnalist` apenas verifica se há patterns retornados.
  4. **ADR 0004:** onde se lê "Fluxo OAuth2 padrão dos provedores (Google/Microsoft)", propor "Fluxo OAuth2 do Google para Gmail nesta PoC; Microsoft é extensão futura não implementada". O código usa `Google.Apis.Auth` e `imap.gmail.com`.
- **Item já registrado:** a divergência de `official_domains` (lista na arquitetura × primeiro domínio no código) permanece na DR-004 e não é duplicada aqui.
- **Motivo:** alinhar a documentação ao comportamento implementado sem alterar requisitos, arquitetura ou produto. Sem impacto em código, prazo ou escopo.
- **Estado:** aguardando aprovação do Ethan. Nenhum documento 1 a 3 foi editado.

## DR-021 — Intervalo de funcionalidades no Padrão de Codificação

- **Origem:** conferência documental da Fase 5; o Padrão de Codificação não é um dos cinco documentos da Etapa 32, mas contém referência cruzada ao Documento de Requisitos.
- **Documento afetado:** `padrao_de_codificacao.md`, seção 4, e nota da versão 1.2.
- **Frase atual:** "referenciando F-01 a F-07 (Documento de Requisitos, seção 7)" e "Intervalo de funcionalidades corrigido de F-01 a F-08 para F-01 a F-07, após a remoção da F-08 no Documento de Requisitos v1.2."
- **Frase proposta:** "referenciando F-01 a F-08 (Documento de Requisitos, seção 7)" e nota correspondente ao intervalo vigente.
- **Motivo:** o Documento de Requisitos v1.3 em uso mantém F-08 (Relatório de inconsistências) na seção 7. A referência do Padrão ficou desatualizada. Alteração de baixo impacto, somente documental.
- **Estado:** aguardando aprovação do Ethan.

