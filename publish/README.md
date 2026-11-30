# TCC — Aplicativo de Detecção de Tentativas de Phishing

**DetectorPhishing — versão 1.0.0 | Windows x64**

Aplicativo de monitoramento de e-mails Gmail para identificar possíveis tentativas de phishing. Esta distribuição contém o executável, o runtime .NET 10 e as bibliotecas necessárias, além da base de validação e do manual de instalação.

O aplicativo é uma prova de conceito (PoC) de proteção complementar. Não substitui os filtros de segurança do provedor nem garante a detecção de todas as fraudes. A base fornecida contém principalmente dados sintéticos para validação.

## 1. Requisitos

- Windows 11 de 64 bits, em arquitetura x64 (ambiente de referência).
- [MongoDB Community Server](https://www.mongodb.com/try/download/community), instalado localmente.
- [MongoDB Shell (mongosh)](https://www.mongodb.com/try/download/shell), instalado separadamente e disponível no PATH.
- Conexão com a internet, navegador e conta Gmail para o monitoramento real.
- Credencial OAuth2 do tipo Aplicativo para computador, criada no Google Cloud.
- Permissão para gravar arquivos na pasta Documentos e no perfil do usuário.

A publicação é **self-contained**: não é necessário instalar o SDK ou o runtime do .NET, clonar o repositório ou recompilar o código. Linux não é suportado nativamente; é possível utilizar uma máquina virtual Windows x64 compatível, conforme o manual, sujeita à validação prática.

## 2. Preparar o aplicativo

1. Extraia todo o conteúdo do ZIP para uma pasta local com permissão de escrita.
2. Abra a pasta `publish` extraída, que contém `DetectorPhishing.exe`, `appsettings.json` e a pasta `base`.
3. Abra o PowerShell nessa pasta (digite `powershell` na barra de endereço do Explorador de Arquivos e pressione Enter).

Todos os comandos seguintes devem ser executados nessa pasta, salvo indicação em contrário. Mantenha as bibliotecas publicadas junto ao executável.

## 3. Configurar o MongoDB

Instale o servidor como serviço do Windows e instale o MongoDB Shell. Se necessário, abra outro PowerShell como administrador para iniciar o serviço:

```powershell
Start-Service MongoDB
Get-Service MongoDB
```

O serviço deve estar com status `Running`. Na pasta `publish`, verifique a conexão:

```powershell
mongosh --version
mongosh --quiet --eval "db.runCommand({ ping: 1 })"
```

O aplicativo utiliza, por padrão, `mongodb://localhost:27017` e o banco `phishing_poc`, conforme `appsettings.json`.

**Atenção:** o comando seguinte apaga e recria o conteúdo das coleções `shorteners`, `companies` e `templates` desse banco. Não o execute sobre dados que deseja preservar.

```powershell
mongosh --file .\base\seed.mongo.js
```

Resultado esperado: `Contagens: 200 / 5000 / 5000` e `BASE OK`. Não é necessário repetir o seed a cada execução. Mantenha o MongoDB em funcionamento durante o uso do aplicativo.

## 4. Configurar a autorização Gmail (OAuth2)

1. Acesse o [Google Cloud Console](https://console.cloud.google.com/) e crie ou selecione um projeto.
2. Configure a tela de consentimento OAuth. Se utilizar o modo de teste externo, adicione a conta Gmail que será autorizada à lista de usuários de teste.
3. Configure os escopos solicitados pelo aplicativo: `https://mail.google.com/` e `https://www.googleapis.com/auth/userinfo.email`.
4. Crie um cliente OAuth do tipo **Aplicativo para computador** e obtenha seu `client_id` e `client_secret`.
5. Na pasta `publish`, crie o arquivo de configuração local a partir do exemplo:

```powershell
Copy-Item .\oauth.local.json.example .\oauth.local.json
notepad .\oauth.local.json
```

Preencha os campos com os valores do cliente criado e salve o arquivo:

```json
{
  "client_id": "SEU_CLIENT_ID",
  "client_secret": "SEU_CLIENT_SECRET"
}
```

Não insira a senha do Gmail nesse arquivo. Não compartilhe o arquivo preenchido ou os tokens locais. Para aplicativos externos em modo de teste, a autorização pode precisar ser renovada após sete dias. Consulte o manual para detalhes do procedimento.

## 5. Executar e operar o aplicativo

```powershell
.\DetectorPhishing.exe
```

1. Localize o ícone do aplicativo na bandeja do sistema (inclusive na área de ícones ocultos).
2. Clique com o botão direito e escolha **Autorizar conta de e-mail**.
3. Conclua o consentimento no navegador, selecionando a conta Gmail autorizada.
4. Aguarde o status **Monitorando** antes de enviar uma nova mensagem de teste.
5. Para verificar o fluxo, envie uma mensagem nova para a conta monitorada, contendo `BancoExemplo` no corpo e o endereço fictício `https://bancoexemplo.invalid/login`. Não acesse o link.
6. Se a mensagem chegar à Inbox e for analisada como suspeita, o aplicativo gera um relatório e exibe uma notificação. Clique na notificação para abrir o relatório, ou use **Abrir pasta de relatórios**.

O aplicativo monitora mensagens novas da Inbox, em intervalos de consulta de cinco segundos, sem garantia de latência total. Mensagens anteriores ao início do monitoramento, sem hyperlinks, na lixeira ou sem empresa identificada na base são ignoradas. Mantenha a janela de console aberta; ela pode ser minimizada.

- **Sair da conta:** interrompe o monitoramento e remove o token local; não revoga o consentimento no Google.
- **Sair:** encerra o aplicativo.

## 6. Executar os testes e demonstrações

Encerre a instância normal pelo menu **Sair** antes de iniciar outro modo.

Testes locais, sem necessidade de MongoDB ou de autorização Gmail:

```powershell
.\DetectorPhishing.exe --testes
```

Resultado esperado conforme os registros do projeto: 38 de 38 testes aprovados.

Testes de integração, com MongoDB ativo e base carregada conforme a seção 3:

```powershell
.\DetectorPhishing.exe --testes-integracao
```

Resultado esperado: 3 de 3 testes aprovados. Os resultados devem ser confirmados na máquina em que os comandos forem executados.

Demonstração da notificação, sem monitoramento Gmail:

```powershell
.\DetectorPhishing.exe --demo-notificacao
```

Injeção das 16 amostras locais, com MongoDB ativo e base carregada, sem depender de uma conta Gmail:

```powershell
.\DetectorPhishing.exe --injetar-amostras
```

O modo de injeção usa a pasta `base\amostras` relativa ao diretório atual. Encerre os modos de demonstração e injeção pelo menu **Sair**.

## 7. Arquivos locais e solução de problemas

- Relatórios: `Documentos\Phishing Reports` (local real de Documentos pode variar).
- Logs: `%APPDATA%\PhishingDetector\logs\app.log`.
- Tokens OAuth2: `%APPDATA%\PhishingDetector\tokens` (não compartilhar).

Se o MongoDB estiver indisponível, inicie o serviço e abra o aplicativo novamente. Se `mongosh` não for reconhecido, instale o MongoDB Shell, confira o PATH e reabra o PowerShell. Se a autorização falhar, confira `oauth.local.json`, os usuários de teste e as permissões do cliente OAuth; quando necessário, saia da conta e autorize novamente. Se não houver relatório, confira o status de monitoramento, a presença de uma empresa conhecida e de hyperlinks na mensagem nova, as permissões de escrita e o log.

## 8. Desinstalação

1. Use **Sair da conta** para remover o token local e depois **Sair** para encerrar o aplicativo.
2. Exclua a pasta `publish` extraída, incluindo a configuração OAuth local.
3. Opcionalmente, remova os relatórios e a pasta `%APPDATA%\PhishingDetector`, após preservar os arquivos necessários.
4. Se desejar revogar também o consentimento externo, remova o acesso do aplicativo nas conexões da [Conta Google](https://myaccount.google.com/connections).
5. Remova o banco de validação e desinstale o MongoDB e o MongoDB Shell somente se não forem utilizados por outros projetos. Consulte o manual antes de excluir dados.

## 9. Documentação e código-fonte

- Manual completo: [Guia de Instalação e Uso — Windows e Linux (PDF)](Guia_de_Instalacao_Windows_e_Linux.pdf).
- Código-fonte: [Repositório GitHub](https://github.com/EthanHunt404/TCC-Aplicativo-de-Detect-de-Tentativas-de-Phishing).

Este README destina-se ao pacote executável, não ao ambiente de desenvolvimento. A instalação por terceiro e a execução em máquina limpa devem ser verificadas para comprovar os critérios de aceitação do projeto.
