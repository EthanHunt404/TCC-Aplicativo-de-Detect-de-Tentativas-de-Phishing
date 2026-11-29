# Contrato de Integração

> **Escopo:** contrato do comportamento implementado, inspecionado em 25/11/2026. O fluxo IMAP/OAuth2 já está implementado; sua validação manual com conta de teste permanece separada e não é atestada por este documento.

## 1. Captura e entrada da análise

### 1.1 Fronteira implementada

O fluxo de produção é **Gmail INBOX via IMAP/OAuth2 → `CapturadorImap` → `ExtratorDeConteudo` → `Channel<ConteudoRelevante>` → `ServicoDeAnalise` → `EmailAnalist`**. O `CapturadorImap` conecta-se a `imap.gmail.com:993` com TLS, autentica usando `CredencialEmailOAuth` e abre a INBOX como somente-leitura. A cada cinco segundos consulta UIDs novos; estabelece o primeiro UID a partir de `UIDNEXT`, não recupera mensagens existentes na inicialização e ignora mensagens com marcador Gmail `Trash`. Em falha, atualiza o status e tenta reconectar após 15 segundos. O `Channel` de produção tem capacidade 100, um leitor e múltiplos escritores; o escritor aguarda espaço quando cheio. O modo `--injetar-amostras` continua disponível como caminho de teste, usando arquivos `.eml` locais em vez de IMAP.

### 1.2 Contrato de `ConteudoRelevante`

| Campo | Tipo C# | Valor/regra observada |
|---|---|---|
| `ConteudoBruto` | `string` | Corpo HTML se não vazio; caso contrário, corpo de texto ou `string.Empty`. O construtor rejeita `null`, vazio ou whitespace com `ArgumentException`. |
| `EnderecoRemetente` | `string` | Endereço do primeiro mailbox de `From`, preservado como fornecido pela biblioteca; não há normalização explícita. Se houver hyperlink e não houver endereço, a extração lança `InvalidDataException`. O construtor rejeita `null`, vazio ou whitespace. |
| `EmpresaRemetente` | `string` | O extrator define `string.Empty`; não identifica empresa. O construtor converte valor nulo em `string.Empty`. |
| `Hyperlinks` | `IReadOnlyList<string>` | Lista materializada na ordem de descoberta. Repetições textualmente idênticas são removidas com comparação ordinal. Construtor recebe `IEnumerable<string>`; valor nulo resulta em lista vazia. |

### 1.3 Regras de extração e validação de hyperlinks

- HTML: são examinados os atributos `href` de elementos `<a>`; texto puro: a expressão regular reconhece URLs `http://` ou `https://` até whitespace, `<`, `>`, aspas ou apóstrofo. A pontuação final `. , ; : ! ? ) ] }` é removida somente dos links extraídos do texto. HTML é processado antes do texto.
- Cada valor precisa ser uma URI absoluta com esquema `http` ou `https`; URI relativa, malformada, vazia ou de outro esquema é ignorada. Repetições com o mesmo texto são removidas por comparação ordinal; a string original da URL é preservada.
- Se nenhum hyperlink válido for encontrado, `ExtratorDeConteudo.Extrair` retorna `null` e o chamador não entrega conteúdo à análise. `Extrair(null)` lança `ArgumentNullException`.
- Se houver hyperlink, mas nenhum mailbox em `From`, a extração lança `InvalidDataException`. O remetente é o endereço do primeiro mailbox; não há normalização explícita de maiúsculas/minúsculas.
- `ConteudoRelevante` exige conteúdo bruto e remetente não vazios; converte empresa nula para `string.Empty` e hyperlinks nulos para lista vazia. Não valida individualmente os elementos recebidos no construtor.
- O host é interpretado pela API `Uri`; a extração não reescreve a string armazenada. A consulta a encurtadores compara host sem diferenciar maiúsculas.

### 1.4 Entrega à análise

`ServicoDeAnalise` lê cada `ConteudoRelevante` do canal e chama `EmailAnalist.Analisar`. A identificação da empresa usa `ConteudoBruto`; `EmpresaRemetente` permanece vazia, pois o extrator não a preenche. Retorno `null` de `Analisar` significa mensagem não suspeita ou ignorada. Se nenhuma empresa for identificada (`null`, vazio ou o sentinela `"nenhum"`), a mensagem inteira é ignorada antes da consulta de encurtadores, conforme DR-003. Com empresa conhecida, links curtos podem gerar inconsistência e o remetente/links são comparados com o domínio obtido pelo template. Domínios do remetente, dos hyperlinks e do template são convertidos para minúsculas antes da comparação; o domínio oficial é aceito quando igual ou quando é sufixo separado por ponto (subdomínio). A chave `company` do template, por sua vez, é consultada por igualdade exata. Um relatório só é criado com uma ou mais inconsistências.

### 1.5 Autorização OAuth2 pelo menu da bandeja

O menu de contexto do ícone da bandeja oferece **Autorizar conta de e-mail**. Ao selecionar a opção, a interface muda para o estado `Autorizando` e chama `GuardaOAuth2` pela interface `IAutorizadorOAuth2`. A autorização interativa do Google solicita o escopo `https://mail.google.com/`, abre o fluxo OAuth no navegador padrão do sistema e solicita `select_account`, para que a pessoa escolha a conta Google. O callback local recebe a resposta do Google; após consentimento, a credencial é salva localmente e o estado passa a `Autorizado`. Há uma única chave local de token Gmail para o aplicativo. Durante a autorização, **Autorizar conta de e-mail** fica desabilitado; sucesso habilita **Sair da conta**, e falha/cancelamento retorna a `Sem autorização` e reabilita a autorização para nova tentativa. A notificação informativa do resultado não é um atalho para relatório e seu clique não deve interromper o aplicativo.

**Sair da conta** interrompe e aguarda o encerramento do monitoramento IMAP antes de remover a credencial OAuth local da única conta; o status retorna a `Sem autorização` e uma nova autorização é necessária antes do próximo acesso.

#### Comportamento de captura observado

A INBOX é aberta como somente-leitura. O limite inicial usa `UIDNEXT` e o `UIDVALIDITY` é acompanhado para reinicializar o limite quando a validade muda. Em cada ciclo, a aplicação pesquisa no servidor UIDs existentes a partir do marco inicial e carrega seus resumos; não depende de atualizar localmente `UIDNEXT` após a abertura da pasta. Mensagens com UID anterior ao limite inicial e mensagens com o marcador Gmail `Trash` (sem diferenciar maiúsculas/minúsculas e aceitando barra invertida inicial) não são capturadas. A aplicação consulta a pasta a cada cinco segundos; erros de conexão mudam o estado para `BaseIndisponivel` antes da primeira conexão ou `Reconectando` depois dela e acionam retentativa em 15 segundos. O log local registra o início da sessão e, por UID, o descarte por lixeira, resultado da extração, entrada no canal e tipos de falha; não registra remetente, corpo, hyperlinks, labels nem tokens. Estes detalhes descrevem a implementação observada; a validação manual do fluxo com conta Gmail real ainda é um item posterior do plano.

#### Configuração e uso pelo usuário

1. No Google Cloud Console, crie ou selecione um projeto, configure a tela de consentimento OAuth e crie uma credencial OAuth do tipo **Aplicativo para computador**. Se a tela estiver em modo de teste, adicione a conta que será escolhida como usuária de teste; para permitir contas não cadastradas, publique e conclua a verificação exigida pelo Google para os escopos solicitados.
2. Para executar a partir do código-fonte, coloque `oauth.local.json` na pasta do projeto `DetectorPhishing`, com os campos `client_id` e `client_secret` da credencial. O build copia esse arquivo para a pasta do executável. Não informe endereço Gmail nem senha da conta. O arquivo real é ignorado pelo Git e não deve ser commitado; o exemplo vazio é apenas um modelo. O instalador de distribuição ainda precisa de configuração própria para entregar o Client ID aos usuários finais.
3. Inicie o aplicativo. Clique com o botão direito no ícone da bandeja e escolha **Autorizar conta de e-mail**. O navegador abrirá a página de autorização do Google; escolha a conta Gmail desejada e conceda o acesso solicitado.
4. Ao retornar ao aplicativo, o status deve exibir **Autorizado**. O token OAuth é salvo pelo `Google.Apis.Auth` em `%AppData%\PhishingDetector\tokens`; a aplicação não grava nem exibe o token em logs ou notificações. Para revogar a autorização, remova o acesso do aplicativo na conta Google; o token local também pode ser removido apagando essa pasta quando o aplicativo estiver fechado.
5. Se o arquivo estiver ausente, inválido ou sem `client_id`/`client_secret`, o navegador não abre e o aplicativo apresenta uma janela explicando que é necessário configurar um OAuth Client do tipo **Aplicativo para computador**. Sem um client ID registrado para o aplicativo, o Google não pode iniciar o consentimento. Falhas do provedor, do callback local ou do armazenamento são apresentadas em uma janela com tipo e detalhe técnico da exceção; client ID, client secret e tokens não são exibidos.

Após uma autorização bem-sucedida pelo menu, `IconeBandeja` inicia o monitoramento IMAP; nas inicializações seguintes, `Program` também inicia o monitoramento quando encontra autorização local válida. O fluxo foi implementado, mas a validação manual ponta a ponta com uma conta Gmail real permanece pendente.

## 2. Consulta à base MongoDB

A configuração vem de `appsettings.json`, com `mongo_uri` e `mongo_database`; no ambiente de validação, o banco é `phishing_poc`. A aplicação lê as coleções e não as altera. Na inicialização, a seleção do servidor tem timeout de 5 segundos; se o MongoDB estiver indisponível, `MongoDBInterface` lança `InvalidOperationException` com orientação para verificar o serviço e preserva a exceção do driver como causa. Não há inicialização degradada sem a base. Uma queda após o início continua sendo registrada no fluxo de análise, conforme FL-01.

| Coleção | Documento/campos | Tipos e uso observado |
|---|---|---|
| `shorteners` | Um documento com `list` | `list` é array de registros; cada registro tem `domain: string` e `patterns: string[]`. O carregamento exige documento, campos válidos e domínios sem duplicidade. Os registros são carregados uma vez em estruturas case-insensitive. |
| `companies` | Um documento com `companies` | `companies` é `string[]` com nomes de empresas; o carregamento exige lista válida, nomes não vazios e sem duplicidade. Os nomes são mantidos em memória sem diferenciar maiúsculas/minúsculas. |
| `templates` | Um documento por empresa | `company: string` é chave de igualdade exata e possui índice único; `official_domains: string[]` deve existir e não pode estar vazia. A implementação atual devolve somente o primeiro domínio. |

### 2.1 Contrato de `IConsulta`

| Método | Entrada/validação | Retorno quando não encontra correspondência |
|---|---|---|
| `ConsultarDominiosEncurtamento(string hyperlink)` | Aceita somente URI absoluta HTTP/HTTPS; host é comparado sem diferenciar maiúsculas. | `Array.Empty<string>()` para URL inválida/não HTTP(S) ou host desconhecido; caso conhecido, devolve os padrões registrados (`string[]`). |
| `IdentificarEmpresa(string conteudo)` | `null` lança `ArgumentNullException`; separa palavras por caracteres que não sejam letras/dígitos e procura sequências de 1 a 3 palavras, na ordem do conteúdo, sem diferenciar maiúsculas. | Array de um elemento: `"nenhum"`. Ao encontrar, array de um elemento com a grafia do index (`string[]`). |
| `ConsultarTemplateEmpresa(string empresa)` | Empresa nula/vazia/branca lança `ArgumentException`; consulta igualdade exata em `templates.company`. | `string.Empty` se não houver documento; lança `InvalidDataException` se `official_domains` estiver ausente, vazio ou com primeiro elemento que não seja string. Caso válido, devolve o primeiro domínio como `string`. |

## 3. Resultado, relatório e notificação

`EmailAnalist.Analisar` devolve `RelatorioInconsistencias` apenas quando existe pelo menos uma inconsistência; o construtor exige conteúdo não vazio e uma lista com pelo menos uma `Inconsistencia`. Cada inconsistência contém `Tipo: string` e `Descricao: string`, ambos obrigatórios e não brancos. O relatório contém `Conteudo: string`, `Inconsistencias: IReadOnlyList<Inconsistencia>` e `DataGeracao: DateTime`.

`IGravadorRelatorio.GravarAsync` retorna o caminho do arquivo criado. `GravadorRelatorioTxt` grava em `Documentos\Phishing Reports` (pasta criada se necessário), com nome `relatorio_AAAAMMDD_HHMMSS_mmm.txt`, codificação UTF-8 sem BOM e, em colisão de nome, avança o timestamp em milissegundos até encontrar um nome livre. As linhas, nesta ordem, são:

1. `RELATÓRIO DE INCONSISTÊNCIAS`
2. `Data de geração: <DataGeracao em formato ISO 8601 "O">`
3. `Total de inconsistências: <n>`
4. Uma linha por inconsistência: `<índice>. [<Tipo>] <Descricao>`
5. `--- CONTEÚDO ANALISADO ---`
6. O conteúdo bruto analisado.

Após gravar, `ServicoDeAnalise` chama `INotificador.Notificar(caminho)`. Se a gravação falhar, não há notificação para o relatório não criado; a exceção fica registrada no log local com etapa, tempo e tipo, sem mensagem da exceção ou conteúdo do e-mail. O `NotificadorBandeja` valida que o caminho não está vazio e que o arquivo existe, enfileira notificações concorrentes e exibe o balão com título **E-mail suspeito detectado** e texto **Um e-mail foi marcado como suspeito. Clique para abrir o relatório.** O clique abre o arquivo pelo programa padrão do Windows. Uma exceção durante análise ou notificação não gera relatório de sucesso.

### 3.1 Instrumentação de desempenho (tarefa 30.6)

O `MedidorDeLatencia` (camada Application) registra o instante imediatamente antes da obtenção da mensagem no `CapturadorImap` e associa essa marca ao `ConteudoRelevante` quando a extração termina e o conteúdo é entregue à fila. Quando `ServicoDeAnalise` termina `IGravadorRelatorio.GravarAsync`, o medidor calcula o intervalo entre a captura e o relatório gravado e `RegistroAplicacao` acrescenta ao log local uma linha com `etapa: captura_para_relatorio`, `tempo_ms: <intervalo>` e `resultado: relatorio_criado`. A marca é descartada quando a mensagem não gera relatório, quando a análise falha ou quando a gravação falha. A instrumentação não altera a análise, a notificação nem o conteúdo do relatório, e o log não registra UID, remetente, corpo, hyperlinks nem tokens. A medição cobre da captura até o arquivo `.txt` gravado; não inclui a espera do polling IMAP (5 s) nem o tempo de exibição do balão.

## 4. Contrato × código e divergências

| Contrato | Implementação observada |
|---|---|
| Captura Gmail/IMAP e entrega ao canal | `Infrastructure/CapturadorImap.cs` (`CapturadorImap`), `Infrastructure/ExtratorDeConteudo.cs` (`ExtratorDeConteudo`), `Application/ICapturadorEmail.cs` (`ICapturadorEmail`) |
| Conteúdo, análise e consulta | `Domain/ConteudoRelevante.cs` (`ConteudoRelevante`), `Domain/EmailAnalist.cs` (`EmailAnalist`), `Domain/IConsulta.cs` (`IConsulta`) |
| Acesso à base | `Infrastructure/MongoDBInterface.cs` (`MongoDBInterface`), `Infrastructure/ConfiguracaoAplicacao.cs` (`ConfiguracaoAplicacao`) |
| Fila e coordenação de análise | `Application/ServicoDeAnalise.cs` (`ServicoDeAnalise`), `Presentation/Program.cs` (`Program`, raiz de composição) |
| Modelo do relatório | `Domain/Inconsistencia.cs` (`Inconsistencia`), `Domain/RelatorioInconsistencias.cs` (`RelatorioInconsistencias`) |
| Persistência do relatório | `Application/IGravadorRelatorio.cs` (`IGravadorRelatorio`), `Infrastructure/GravadorRelatorioTxt.cs` (`GravadorRelatorioTxt`) |
| Notificação | `Application/INotificador.cs` (`INotificador`), `Presentation/NotificadorBandeja.cs` (`NotificadorBandeja`) |
| Medição de latência captura → relatório | `Application/MedidorDeLatencia.cs` (`MedidorDeLatencia`), `Application/ServicoDeAnalise.cs` (`ServicoDeAnalise`), `Infrastructure/CapturadorImap.cs` (`CapturadorImap`) |

**Divergência já registrada em DR-004 (`DocRequests.md`):** a arquitetura §3.4 representa `official_domains` como uma lista e §2.3.6 exige comparar com todos; o contrato de `IConsulta` e `EmailAnalist` atualmente usa apenas o primeiro domínio. A decisão de corrigir código ou documentação continua pendente; este contrato registra o comportamento atual e não altera as regras de análise. O estado atual da implementação IMAP substitui a descrição histórica de ausência de captura registrada na DR-004; a captura ponta a ponta com conta real ainda aguarda validação manual.

## Controle de Versão do Documento

| Versão | Data | Item alterado | Razão e impacto |
|---|---|---|---|
| 1.6 | 29/11/2026 | Instrumentação de desempenho (tarefa 30.6) | Registra a medição captura → relatório no log local, sem conteúdo de e-mail, UID ou tokens; não altera o fluxo funcional nem o formato do relatório. |
| 1.5 | 25/11/2026 | Inicialização sem MongoDB (DR-016) | Timeout de seleção do servidor de 5 s; lança erro explícito e não inicia degradado. Falhas MongoDB após inicialização permanecem tratadas pela análise/log. |
| 1.4 | 25/11/2026 | Falha de gravação e notificação (DR-014) | Não notifica quando não há relatório criado; mantém log local seguro com etapa, tempo e tipo da exceção, sem conteúdo de e-mail nem mensagem da exceção. |
| 1.3 | 25/11/2026 | Pesquisa de UIDs novos no servidor IMAP | O polling busca UIDs após o marco inicial diretamente no servidor em vez de depender da atualização de `UIDNEXT` em cache após abrir a INBOX; preserva o limite temporal e o filtro de lixeira. |
| 1.2 | 25/11/2026 | Diagnóstico seguro da captura IMAP | O log identifica início de sessão e etapas da captura por UID, sem registrar remetente, corpo, hyperlinks, labels ou tokens; permite localizar em qual fronteira uma mensagem deixa de avançar. |
| 1.1 | 25/11/2026 | Diagnóstico seguro de falhas no processamento | O log local registra etapa, tempo e tipo da exceção, sem registrar a mensagem da exceção nem conteúdo de e-mail; facilita separar falhas de análise, gravação e notificação. |
| 1.0 | 25/11/2026 | Contrato completo das fronteiras Capturador→análise, MongoDB, relatório e Presentation | Atualiza o rascunho com a implementação atual do IMAP, validações, formatos e tabela Contrato × código; registra a divergência de domínios oficiais já aberta em DR-004. A validação manual com Gmail real permanece pendente. |
| 0.9 (rascunho parcial) | 18/11/2026 | Estado persistido da conta e regressões OAuth | App restaura o estado da única credencial salva; CT-24/CT-25 cobrem retry/logout. Captura IMAP ainda não existe. |
| 0.8 (rascunho parcial) | 18/11/2026 | Retry OAuth, conta Gmail única e logout local | Falha reabilita autorização; logout apaga a única credencial salva. Monitoramento IMAP ainda não existe. |
| 0.7 (rascunho parcial) | 18/11/2026 | Configuração OAuth local no build | O build copia `oauth.local.json` ignorado pelo Git; distribuição/instalador permanece sem provisionamento de Client. |
| 0.6 (rascunho parcial) | 18/11/2026 | Roteamento de clique e pré-requisito OAuth Client | Cliques em balões informativos não abrem relatório; configuração ausente recebe orientação explícita. OAuth real não foi executado neste ambiente. |
| 0.5 (rascunho parcial) | 16/11/2026 | Diagnóstico de falhas OAuth | Exibe tipo e detalhe técnico em janela própria, redigindo credenciais; não atesta autorização executada. |
| 0.4 (rascunho parcial) | 16/11/2026 | Seleção de conta Google no fluxo OAuth | Remove o e-mail fixo e documenta o seletor de contas; o OAuth Client desktop continua necessário. |
| 0.3 (rascunho parcial) | 16/11/2026 | Configuração local e procedimento de autorização pelo menu | Orienta a criação e o uso de OAuth Client de desktop; não contém credenciais nem atesta autorização executada. |
| 0.2 (rascunho parcial) | 16/11/2026 | Autorização OAuth2 pelo menu de contexto | Documenta o fluxo implementado; não atesta captura IMAP nem autorização executada. |
| 0.1 (rascunho parcial) | 16/11/2026 | Fronteira de extração e entrada da análise (tarefa 26.1) | Preparação de leitura do fluxo atual; não registra execução ponta a ponta. |
