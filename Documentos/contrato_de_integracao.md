# Contrato de Integração

> **Rascunho parcial — tarefa 26.1.** Inspeção estática do código em 16/11/2026. Não é um contrato final nem registro de fluxo executado. A implementação atual não contém a classe `Capturador` nem o monitoramento IMAP/OAuth2 descrito na arquitetura; a fronteira real de captura está ausente. As divergências estão registradas em `DocRequests.md` para decisão do Ethan. Não comitado.

## 1. Captura e entrada da análise — estado observado

### 1.1 Fronteira implementada

Não há classe `Capturador` no código-fonte atual e não existe captura de e-mail por IMAP/OAuth2. A classe `ExtratorDeConteudo` converte um `MimeMessage` fornecido pelo chamador em `ConteudoRelevante?`; ela não monitora nem lê uma caixa de entrada. No modo `--injetar-amostras`, `Program` lê arquivos `.eml` locais, chama o extrator e escreve os resultados não nulos em um canal consumido por `ServicoDeAnalise`. Portanto, o fluxo observado é **arquivo de amostra → `ExtratorDeConteudo` → canal → `ServicoDeAnalise` → `EmailAnalist`**, e não captura IMAP.

### 1.2 Contrato de `ConteudoRelevante`

| Campo | Tipo C# | Valor/regra observada |
|---|---|---|
| `ConteudoBruto` | `string` | Corpo HTML se não vazio; caso contrário, corpo de texto ou `string.Empty`. O construtor rejeita `null`, vazio ou whitespace com `ArgumentException`. |
| `EnderecoRemetente` | `string` | Endereço do primeiro mailbox de `From`, preservado como fornecido pela biblioteca; não há normalização explícita. Se houver hyperlink e não houver endereço, a extração lança `InvalidDataException`. O construtor rejeita `null`, vazio ou whitespace. |
| `EmpresaRemetente` | `string` | O extrator define `string.Empty`; não identifica empresa. O construtor converte valor nulo em `string.Empty`. |
| `Hyperlinks` | `IReadOnlyList<string>` | Lista materializada na ordem de descoberta. Repetições textualmente idênticas são removidas com comparação ordinal. Construtor recebe `IEnumerable<string>`; valor nulo resulta em lista vazia. |

### 1.3 Regras de extração e validação de hyperlinks

- HTML: são examinados atributos `href` de elementos `<a>`; texto puro: são reconhecidas ocorrências de `http://` ou `https://` até whitespace ou delimitadores especificados na expressão regular. Pontuação final `. , ; : ! ? ) ] }` é removida dos links encontrados no texto.
- Cada valor precisa ser uma URI absoluta com esquema `http` ou `https`; URI relativa, malformada, vazia ou de outro esquema é ignorada, não causa falha da mensagem.
- Se nenhum hyperlink válido for encontrado, `ExtratorDeConteudo.Extrair` retorna `null` e o chamador não entrega conteúdo à análise.
- `Extrair(null)` lança `ArgumentNullException`. `ConteudoRelevante` não valida individualmente os elementos dos hyperlinks recebidos; a validação de URL acontece no extrator e, para consulta de encurtadores, novamente em `MongoDBInterface`.
- O host da URI é interpretado pela API `Uri`; a extração não reescreve nem normaliza a string do hyperlink armazenada. A comparação de domínios de encurtadores no conjunto é case-insensitive.

### 1.4 Entrega à análise

`ServicoDeAnalise` lê `ConteudoRelevante` do `ChannelReader` e chama `EmailAnalist.Analisar`. A análise retorna `RelatorioInconsistencias?`: relatório quando há inconsistência; `null` quando não há hyperlink, empresa não identificada ou inconsistência. A identificação de empresa usa `ConteudoBruto`; a propriedade `EmpresaRemetente` não é preenchida pela extração atual. A aplicação ignora a mensagem cuja empresa não é identificada, de acordo com DR-003.

### 1.5 Autorização OAuth2 pelo menu da bandeja

O menu de contexto do ícone da bandeja oferece **Autorizar conta de e-mail**. Ao selecionar a opção, a interface muda para o estado `Autorizando` e chama `GuardaOAuth2` pela interface `IAutorizadorOAuth2`. A autorização interativa do Google solicita o escopo `https://mail.google.com/`, abre o fluxo OAuth no navegador padrão do sistema e solicita `select_account`, para que a pessoa escolha a conta Google. O callback local recebe a resposta do Google; após consentimento, a credencial é salva localmente e o estado passa a `Autorizado`. Há uma única chave local de token Gmail para o aplicativo. Durante a autorização, **Autorizar conta de e-mail** fica desabilitado; sucesso habilita **Sair da conta**, e falha/cancelamento retorna a `Sem autorização` e reabilita a autorização para nova tentativa. A notificação informativa do resultado não é um atalho para relatório e seu clique não deve interromper o aplicativo.

**Sair da conta** remove a credencial OAuth local da única conta e retorna o status a `Sem autorização`; uma nova autorização é necessária antes do próximo acesso. A captura/monitoramento IMAP não está implementada no checkout atual. Quando for integrada, o logout deverá primeiro interromper a sessão de monitoramento e então remover o token.

#### Limites obrigatórios da futura captura Gmail/IMAP

A captura deve observar apenas mensagens novas recebidas depois que o monitoramento começar, dentro da caixa de entrada normal. Mensagens que já existiam antes do início não podem ser varridas nem analisadas retroativamente. Mensagens na lixeira devem ser excluídas, inclusive se chegaram depois do início do monitoramento. Esses limites são critérios de aceite para a captura IMAP futura; ainda não estão implementados neste checkout.

#### Configuração e uso pelo usuário

1. No Google Cloud Console, crie ou selecione um projeto, configure a tela de consentimento OAuth e crie uma credencial OAuth do tipo **Aplicativo para computador**. Se a tela estiver em modo de teste, adicione a conta que será escolhida como usuária de teste; para permitir contas não cadastradas, publique e conclua a verificação exigida pelo Google para os escopos solicitados.
2. Para executar a partir do código-fonte, coloque `oauth.local.json` na pasta do projeto `DetectorPhishing`, com os campos `client_id` e `client_secret` da credencial. O build copia esse arquivo para a pasta do executável. Não informe endereço Gmail nem senha da conta. O arquivo real é ignorado pelo Git e não deve ser commitado; o exemplo vazio é apenas um modelo. O instalador de distribuição ainda precisa de configuração própria para entregar o Client ID aos usuários finais.
3. Inicie o aplicativo. Clique com o botão direito no ícone da bandeja e escolha **Autorizar conta de e-mail**. O navegador abrirá a página de autorização do Google; escolha a conta Gmail desejada e conceda o acesso solicitado.
4. Ao retornar ao aplicativo, o status deve exibir **Autorizado**. O token OAuth é salvo pelo `Google.Apis.Auth` em `%AppData%\PhishingDetector\tokens`; a aplicação não grava nem exibe o token em logs ou notificações. Para revogar a autorização, remova o acesso do aplicativo na conta Google; o token local também pode ser removido apagando essa pasta quando o aplicativo estiver fechado.
5. Se o arquivo estiver ausente, inválido ou sem `client_id`/`client_secret`, o navegador não abre e o aplicativo apresenta uma janela explicando que é necessário configurar um OAuth Client do tipo **Aplicativo para computador**. Sem um client ID registrado para o aplicativo, o Google não pode iniciar o consentimento. Falhas do provedor, do callback local ou do armazenamento são apresentadas em uma janela com tipo e detalhe técnico da exceção; client ID, client secret e tokens não são exibidos.

Esta ação autoriza e armazena localmente a credencial; **não inicia por si só uma sessão IMAP nem captura mensagens**. A captura IMAP e os testes subsequentes permanecem pendentes de implementação/integração.

## 2. Divergências e limites deste rascunho

A fronteira de captura IMAP descrita na arquitetura ainda não está implementada no código atual; o usuário confirmou que a arquitetura/documentação deve ser mantida. A extração local de amostras descrita na seção 1.1 é o único caminho atual até a análise. Também foi identificada uma divergência na leitura de domínios oficiais descrita no DR-004 de `DocRequests.md`. Este rascunho registra somente o observado.

## Controle de Versão do Documento

| Versão | Data | Item alterado | Razão e impacto |
|---|---|---|---|
| 0.9 (rascunho parcial) | 18/11/2026 | Estado persistido da conta e regressões OAuth | App restaura o estado da única credencial salva; CT-24/CT-25 cobrem retry/logout. Captura IMAP ainda não existe. |
| 0.8 (rascunho parcial) | 18/11/2026 | Retry OAuth, conta Gmail única e logout local | Falha reabilita autorização; logout apaga a única credencial salva. Monitoramento IMAP ainda não existe. |
| 0.7 (rascunho parcial) | 18/11/2026 | Configuração OAuth local no build | O build copia `oauth.local.json` ignorado pelo Git; distribuição/instalador permanece sem provisionamento de Client. |
| 0.6 (rascunho parcial) | 18/11/2026 | Roteamento de clique e pré-requisito OAuth Client | Cliques em balões informativos não abrem relatório; configuração ausente recebe orientação explícita. OAuth real não foi executado neste ambiente. |
| 0.5 (rascunho parcial) | 16/11/2026 | Diagnóstico de falhas OAuth | Exibe tipo e detalhe técnico em janela própria, redigindo credenciais; não atesta autorização executada. |
| 0.4 (rascunho parcial) | 16/11/2026 | Seleção de conta Google no fluxo OAuth | Remove o e-mail fixo e documenta o seletor de contas; o OAuth Client desktop continua necessário. |
| 0.3 (rascunho parcial) | 16/11/2026 | Configuração local e procedimento de autorização pelo menu | Orienta a criação e o uso de OAuth Client de desktop; não contém credenciais nem atesta autorização executada. |
| 0.2 (rascunho parcial) | 16/11/2026 | Autorização OAuth2 pelo menu de contexto | Documenta o fluxo implementado; não atesta captura IMAP nem autorização executada. |
| 0.1 (rascunho parcial) | 16/11/2026 | Fronteira de extração e entrada da análise (tarefa 26.1) | Preparação de leitura do fluxo atual; não registra execução ponta a ponta. |
