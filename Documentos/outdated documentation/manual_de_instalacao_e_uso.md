# Manual de Instalação e Uso

Aplicativo de Detecção de Tentativas de Phishing por Correio Eletrônico — Etapa 32 do Plano da Fase 5

> **Escopo deste manual:** instalar e operar a PoC em Windows, com MongoDB local, credencial OAuth2 do Google e o aplicativo em execução na bandeja do sistema. O manual foi escrito a partir do produto implementado em 29/11/2026. Passos que dependem de conta Google, de interação com a bandeja ou de uma máquina limpa estão marcados como **[Humano]** e não foram executados pelo agente nesta fase.

---

## 1. Requisitos de ambiente

| Item | Requisito | Como conferir |
|---|---|---|
| Sistema operacional | Windows 10 ou Windows 11, 64 bits. O projeto foi validado em Windows 11 Home 10.0.26300. | `Get-CimInstance Win32_OperatingSystem \| Select-Object Caption,Version` |
| .NET | SDK .NET 10 para compilar; runtime .NET Desktop 10 para executar o build publicado. Validado com SDK 11.0.100 e runtime 10.0.15. | `dotnet --version` e `dotnet --list-runtimes` |
| MongoDB | MongoDB Community Server local, em `localhost:27017`. A aplicação não inicia sem a base disponível (DR-016). | `Get-Service MongoDB` |
| Conta de e-mail | Conta Gmail de teste, autorizada pelo fluxo OAuth2. Não é necessário informar a senha da conta em nenhum momento. | Seção 5 |
| Credencial OAuth2 | OAuth Client do tipo **Aplicativo para computador**, criado no Google Cloud Console. | Seção 5 |
| Espaço em disco | Pequeno; os relatórios são arquivos `.txt`. A base local ocupa poucos megabytes. | `Get-PSDrive C` |

> **Premissas da PoC (DR-017):** MongoDB disponível e conectividade de rede são premissas operacionais. O aplicativo não precisa se recuperar de queda do MongoDB em tempo de execução, de interrupção de rede ou de revogação externa do consentimento OAuth. O fail-fast na inicialização (DR-016) e o logout local continuam implementados.

---

## 2. Instalar e iniciar o MongoDB local

| Passo | Ação ou comando | Resultado esperado |
|---|---|---|
| 2.1 | Instale o MongoDB Community Server para Windows, mantendo a opção de instalar como serviço. | O serviço `MongoDB` aparece na lista de serviços. |
| 2.2 | Abra o PowerShell como administrador e execute `Start-Service MongoDB`. | O comando termina sem erro. |
| 2.3 | Execute `Get-Service MongoDB`. | `Status` igual a `Running`. |
| 2.4 | Execute `mongosh --quiet --eval "db.runCommand({ ping: 1 })"`. | A resposta contém `ok: 1`. |

Se o serviço não existir, inicie o `mongod` manualmente com o caminho de dados padrão e mantenha o processo em execução antes de abrir o aplicativo.

---

## 3. Carregar a base de validação

A aplicação lê três coleções do banco `phishing_poc`: `shorteners`, `companies` e `templates`. O script `base\seed.mongo.js` limpa e recria essas coleções.

| Passo | Ação ou comando | Resultado esperado |
|---|---|---|
| 3.1 | Na raiz do repositório, execute `mongosh --file base\seed.mongo.js`. | O script imprime `Contagens: 200 / 5000 / 5000` e `BASE OK`. |
| 3.2 | Execute `mongosh --quiet --eval "db.getSiblingDB('phishing_poc').templates.countDocuments({})"`. | `5000`. |
| 3.3 | Execute `mongosh --quiet --eval "db.getSiblingDB('phishing_poc').templates.getIndexes().map(i => i.name)"`. | A lista contém `company_unique`. |
| 3.4 | Execute `mongosh --quiet --eval "db.getSiblingDB('phishing_poc').shorteners.findOne().list.length"`. | `200`. |
| 3.5 | Execute `mongosh --quiet --eval "db.getSiblingDB('phishing_poc').companies.findOne().companies.length"`. | `5000`. |

> **Atenção:** o seed apaga o conteúdo atual das três coleções do banco `phishing_poc`. Não execute o script em uma base que você queira preservar.

---

## 4. Obter e compilar o aplicativo

| Passo | Ação ou comando | Resultado esperado |
|---|---|---|
| 4.1 | Clone o repositório e abra a raiz do projeto no PowerShell. | A pasta contém `DetectorPhishing.sln`, `DetectorPhishing\` e `base\`. |
| 4.2 | Execute `dotnet build DetectorPhishing\DetectorPhishing.csproj`. | `Build succeeded`, com 0 erros. |
| 4.3 | Opcional, para gerar uma pasta executável: `dotnet publish DetectorPhishing\DetectorPhishing.csproj -c Release -o publish`. | A pasta `publish\` contém `DetectorPhishing.exe`, `appsettings.json` e as dependências. |
| 4.4 | Se for usar o build publicado, copie `base\` para a pasta de onde o executável será iniciado, caso pretenda usar o modo de injeção de amostras. | `publish\base\amostras\S-01.eml` etc. existem. |

> O aplicativo é uma PoC sem instalador próprio. A distribuição atual é a pasta de build/publicação. O instalador para usuários finais ainda depende da DR-010.

---

## 5. Configurar a credencial OAuth2 do Google

Nenhuma senha de conta é solicitada ou armazenada. O aplicativo usa OAuth2 com uma credencial do tipo **Aplicativo para computador**.

| Passo | Ação ou comando | Resultado esperado |
|---|---|---|
| 5.1 | Acesse o Google Cloud Console, crie ou selecione um projeto. | O projeto aparece selecionado no topo da página. |
| 5.2 | Configure a tela de consentimento OAuth. Se ela estiver em modo de teste, cadastre a conta Gmail que será usada como **usuária de teste**. | A conta aparece na lista de usuários de teste. |
| 5.3 | Crie uma credencial OAuth do tipo **Aplicativo para computador**. | O Google exibe `client_id` e `client_secret`. |
| 5.4 | Copie `DetectorPhishing\oauth.local.json.example` para `DetectorPhishing\oauth.local.json` e preencha os dois campos com os valores da credencial. | O arquivo tem o formato abaixo; nenhum valor real deve ser commitado ou compartilhado. |
| 5.5 | Para o build publicado, coloque o `oauth.local.json` ao lado de `DetectorPhishing.exe`. | O arquivo existe na mesma pasta do executável. |
| 5.6 | Confirme que `oauth.local.json` está ignorado pelo Git: `git check-ignore DetectorPhishing\oauth.local.json`. | O comando imprime o caminho do arquivo. |

Formato do arquivo (sem valores reais):

```json
{
  "client_id": "COLE_AQUI_O_CLIENT_ID",
  "client_secret": "COLE_AQUI_O_CLIENT_SECRET"
}
```

> **Segurança:** não grave `client_id`, `client_secret` ou tokens em documentos, logs, prints ou commits. O build copia `oauth.local.json` para a pasta de saída; não distribua essa pasta com o arquivo preenchido. Para outra máquina, crie o arquivo localmente com a credencial apropriada.

---

## 6. Iniciar o aplicativo

| Passo | Ação ou comando | Resultado esperado |
|---|---|---|
| 6.1 | Na raiz do repositório, execute `dotnet run --project DetectorPhishing\DetectorPhishing.csproj`. | O aplicativo inicia e mostra o ícone de escudo na bandeja do sistema. A janela de console do processo permanece aberta enquanto o aplicativo roda; ela pode ser minimizada, mas não deve ser fechada. |
| 6.2 | Ou, se estiver usando o build publicado, execute `publish\DetectorPhishing.exe` a partir da pasta que contém `appsettings.json` e `oauth.local.json`. | O ícone aparece na bandeja. O executável é do tipo console, então uma janela de console também permanece aberta; fechá-la encerra o aplicativo. |
| 6.3 | Passe o mouse sobre o ícone. | O texto começa com `Phishing Detector - ...`. |
| 6.4 | Clique com o botão direito no ícone. | O menu mostra `Status`, `Autorizar conta de e-mail`, `Sair da conta`, `Abrir pasta de relatórios` e `Sair`. |

No primeiro início, o status esperado é `Sem autorização`, pois ainda não há token local.

> Se o MongoDB não estiver disponível, o aplicativo interrompe a inicialização com uma mensagem explícita no console pedindo para verificar o serviço. Inicie o MongoDB e abra o aplicativo novamente (FL-01).

---

## 7. Autorizar a conta Gmail e iniciar o monitoramento

**[Humano]** Estes passos dependem da conta Google e da interação com o navegador e a bandeja.

| Passo | Ação | Resultado esperado |
|---|---|---|
| 7.1 | Clique com o botão direito no ícone e escolha **Autorizar conta de e-mail**. | O status muda para `Autorizando` e o navegador padrão abre a página de consentimento do Google. |
| 7.2 | Escolha a conta Gmail de teste e conceda o acesso solicitado. | O Google retorna ao aplicativo; o status passa a `Autorizado` e depois `Monitorando`. |
| 7.3 | Se o consentimento for recusado ou falhar, confira a janela de erro. | A janela informa o tipo e a causa; o status volta a `Sem autorização` e o item **Autorizar conta de e-mail** fica habilitado para nova tentativa. |
| 7.4 | Envie para a conta autorizada uma mensagem nova contendo a palavra `BancoExemplo` no corpo e um hyperlink fictício, por exemplo `https://bancoexemplo.invalid/login`. | A mensagem chega à Inbox. O aplicativo a captura no próximo ciclo de consulta (a cada 5 segundos). |
| 7.5 | Observe a bandeja. | Aparece o balão **E-mail suspeito detectado** com o texto `Um e-mail foi marcado como suspeito. Clique para abrir o relatório.` |
| 7.6 | Clique no balão. | O Windows abre o arquivo `.txt` do relatório no programa padrão. |

> **Limite do fluxo real:** o remetente Gmail real não pertence ao domínio empresarial fictício. Por isso, uma mensagem enviada pela própria conta de teste tende a gerar também uma inconsistência de remetente. Isso é esperado e está registrado na DR-013; não falsifique o remetente.

### 7.1 O que o aplicativo monitora

- Somente a Inbox principal, aberta como somente-leitura.
- Somente mensagens novas recebidas depois do início do monitoramento; mensagens antigas não são analisadas.
- Mensagens na lixeira são ignoradas.
- Mensagens sem hyperlink são ignoradas.
- Mensagens cuja empresa não é identificada no Index de empresas são ignoradas por completo (DR-003).

---

## 8. Onde ficam os arquivos

| Conteúdo | Local | Observação |
|---|---|---|
| Relatórios | `<Documentos do usuário>\Phishing Reports\relatorio_AAAAMMDD_HHMMSS_mmm.txt` | O caminho de Documentos pode estar redirecionado para o OneDrive. Para descobrir o caminho real, execute `[Environment]::GetFolderPath('MyDocuments')`. |
| Log local | `%APPDATA%\PhishingDetector\logs\app.log` | Registra etapa, tempo e tipo de falha; não registra remetente, corpo, hyperlinks nem tokens. |
| Token OAuth2 | `%APPDATA%\PhishingDetector\tokens` | Contém a credencial local da conta. Não compartilhe nem versione essa pasta. |

Formato do relatório `.txt`, em UTF-8 sem BOM, nesta ordem:

```text
RELATÓRIO DE INCONSISTÊNCIAS
Data de geração: <data em ISO 8601>
Total de inconsistências: <n>
1. [<Tipo>] <Descrição>
...
--- CONTEÚDO ANALISADO ---
<conteúdo bruto analisado>
```

Tipos de inconsistência observados: `LinkEncurtado`, `HyperlinkDivergente` e `EnderecoRemetenteDivergente`.

---

## 9. Encerrar o aplicativo e sair da conta

| Passo | Ação | Resultado esperado |
|---|---|---|
| 9.1 | Para encerrar o aplicativo, clique com o botão direito no ícone e escolha **Sair**. | O ícone desaparece e o processo termina. |
| 9.2 | Para encerrar somente o monitoramento e remover a credencial local, escolha **Sair da conta**. | O monitoramento é interrompido, o token local é removido e o status volta a `Sem autorização`. |
| 9.3 | Para voltar a monitorar, escolha **Autorizar conta de e-mail** novamente. | Um novo consentimento é solicitado. |

> **Limite:** **Sair da conta** remove a credencial local e encerra a sessão do aplicativo. Ele não revoga nem detecta a revogação do consentimento na conta Google. A revogação externa é responsabilidade da gestão da conta Google e está fora do escopo de tratamento desta PoC (DR-017).

---

## 10. Testes locais e modo de injeção

Os testes não substituem a validação manual com Gmail real; eles verificam as fronteiras e a integração com o MongoDB local.

| Passo | Ação ou comando | Resultado esperado |
|---|---|---|
| 10.1 | Na raiz do repositório, execute `dotnet run --project DetectorPhishing\DetectorPhishing.csproj -- --testes`. | `38 de 38 testes passaram`. |
| 10.2 | Com o MongoDB e o seed carregados, execute `dotnet run --project DetectorPhishing\DetectorPhishing.csproj -- --testes-integracao`. | `3 de 3 testes passaram`, incluindo a medição de captura até o relatório. |
| 10.3 | Para ver um balão de demonstração, execute `dotnet run --project DetectorPhishing\DetectorPhishing.csproj -- --demo-notificacao`. | O balão de exemplo aparece; feche o aplicativo pelo menu **Sair**. |
| 10.4 | Para injetar as amostras locais, execute `dotnet run --project DetectorPhishing\DetectorPhishing.csproj -- --injetar-amostras` na raiz do repositório. | As amostras com hyperlink são analisadas; as suspeitas geram relatório e notificação; S-11 e S-16 são ignoradas. |

> O modo `--injetar-amostras` lê `base\amostras` a partir do diretório atual. Execute-o na raiz do repositório ou copie a pasta `base` para o diretório do executável.

---

## 11. Solução de problemas (FL-01 a FL-05)

| Falha | Sintoma | Ação | Resultado esperado |
|---|---|---|---|
| FL-01 — MongoDB indisponível na inicialização | O aplicativo não abre e o console mostra erro explícito sobre o MongoDB. | Execute `Get-Service MongoDB` e `Start-Service MongoDB`; confira `localhost:27017`. Abra o aplicativo novamente. | O aplicativo inicia e o status fica `Sem autorização` ou `Autorizado`. |
| FL-01 — MongoDB cai durante a execução | Uma mensagem pode não ser analisada; a falha aparece no log. | Restaure o serviço. A recuperação automática de queda em runtime não é exigida pela DR-017. | O aplicativo continua; mensagens afetadas não geram relatório/notificação falsos. |
| FL-02 — rede interrompida | O status pode ir para `Reconectando` ou `Base indisponível`. | Restabeleça a rede. A recuperação de queda de rede não é critério desta PoC (DR-017). | O aplicativo tenta reconectar; não há garantia testada de continuidade. |
| FL-03 — autorização recusada ou expirada | O status volta a `Sem autorização`; a análise não ocorre. | Use **Autorizar conta de e-mail** novamente. Se o status ainda estiver `Autorizado`, `Monitorando` ou `Reconectando`, use antes **Sair da conta** para remover o token local. | Novo consentimento é solicitado; o monitoramento volta após a autorização. |
| FL-03 — revogação externa no Google | O aplicativo não detecta a revogação automaticamente. | Autorize novamente pelo menu. | Um novo token local é obtido. |
| FL-04 — falha ao gravar relatório | Nenhum balão é exibido para o relatório não criado; o log registra a etapa e o tipo da falha. | Verifique permissões da pasta `Phishing Reports`, espaço em disco e se o arquivo não está bloqueado. | A aplicação continua; o próximo relatório pode ser gravado e notificado. |
| FL-05 — mensagem sem corpo, só com anexo ou HTML malformado | A mensagem é ignorada ou processada sem exceção não tratada. | Nenhuma ação; é o comportamento esperado. | Nenhum relatório é gerado para mensagem sem hyperlink. |
| OAuth Client ausente ou inválido | O navegador não abre; a janela explica que falta configurar um OAuth Client do tipo Aplicativo para computador. | Preencha `client_id` e `client_secret` em `oauth.local.json`, ao lado do executável ou na pasta do projeto. | O fluxo de autorização abre no navegador. |
| Nenhum relatório é gerado | A mensagem chega, mas não há balão. | Confira o status (`Monitorando`), o log, se a mensagem é nova, se tem hyperlink e se a empresa está no Index de empresas. | Uma mensagem nova, com hyperlink e empresa conhecida, gera análise. |

---

## 12. Desinstalação

| Passo | Ação | Resultado esperado |
|---|---|---|
| 12.1 | Escolha **Sair** no menu da bandeja. | O processo termina. |
| 12.2 | Apague a pasta do build/publicação do aplicativo. | O executável e as dependências são removidos. |
| 12.3 | Opcional: apague `%APPDATA%\PhishingDetector` para remover token e logs locais. | A próxima instalação começa sem credencial salva. |
| 12.4 | Opcional: apague a pasta `Phishing Reports` em Documentos. | Os relatórios gerados são removidos. |
| 12.5 | Opcional: pare o serviço MongoDB ou remova o MongoDB, se não for usado por outro projeto. | O serviço deixa de consumir recursos. |

---

## 13. Limitações conhecidas desta versão

- A implementação cobre **Gmail** via IMAP/OAuth2. A portabilidade a outros provedores (por exemplo, Microsoft 365/Outlook) está prevista como requisito, mas não foi implementada nesta PoC.
- A comparação de domínios oficiais usa somente o primeiro domínio do template. A divergência entre a lista `official_domains` da arquitetura e o comportamento atual está registrada na DR-004 e aguarda decisão humana.
- A verificação de encurtadores identifica o domínio registrado; os `patterns` do seed são informativos e não são usados para casar o caminho do link. A divergência de redação está registrada em DocRequest.
- O CT-19 (instalação por terceiro em máquina limpa) não foi executado nesta fase; está pendente para a Etapa 33.
- MongoDB disponível, conectividade de rede e consentimento OAuth válido são premissas. Recuperação de queda do MongoDB em runtime, de rede e de revogação externa OAuth está fora do escopo de tratamento (DR-017).
- A distribuição atual não é um instalador: o `oauth.local.json` precisa ser colocado manualmente ao lado do executável. A DR-010 permanece pendente.

---

## Controle de Versão do Documento

| Versão | Data | Item alterado | Razão e impacto |
|---|---|---|---|
| 1.1 | 29/11/2026 | Janela de console e FL-03 | Esclarece que o executável atual é do tipo console e mantém uma janela aberta durante a execução; ajusta a recuperação de autorização para o estado real dos itens de menu. |
| 1.0 | 29/11/2026 | Emissão inicial | Manual de instalação e uso da PoC, escrito a partir do produto implementado. Cobre requisitos, MongoDB, seed, OAuth2, execução, bandeja, relatórios, encerramento, testes e FL-01 a FL-05. Passos dependentes de conta Google/bandeja marcados como humanos. |
