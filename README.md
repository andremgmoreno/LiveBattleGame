# LiveBattleGame

**Um jogo 2D em Unity que transforma a atividade do chat de lives em ações de batalha em tempo real.** O projeto integra TikTok, Twitch e YouTube, com uma camada de gameplay própria e um serviço .NET separado para acompanhar o chat do YouTube.

**Tecnologias:** Unity 2022.3.62f3 · C# · .NET 10 · Unity Test Framework · Git LFS

## O projeto

O desafio central é conectar plataformas com protocolos e eventos diferentes sem deixar a lógica de cada integração espalhar-se pelo gameplay. As bridges recebem os eventos, os adaptadores os convertem para o formato do jogo e os sistemas de batalha executam ataques, presentes e reações.

O resultado é uma experiência interativa em que a audiência participa da batalha durante a transmissão. O jogo inclui simuladores para exercitar os fluxos sem conectar a uma live.

## Capturas de tela

<table>
  <tr>
    <th>TikTok Live</th>
    <th>YouTube Live</th>
    <th>Twitch</th>
  </tr>
  <tr>
    <td><img src="docs/images/tiktok-live-chat.png" alt="LiveBattleGame com chat do TikTok" width="280"></td>
    <td><img src="docs/images/youtube-live-chat.png" alt="LiveBattleGame com chat do YouTube" width="280"></td>
    <td><img src="docs/images/twitch-live-chat.png" alt="LiveBattleGame com chat da Twitch" width="280"></td>
  </tr>
</table>

Os assets visuais e sonoros criados para o jogo são de minha autoria.

## Funcionalidades

- Integrações com TikTok, Twitch e YouTube Live.
- Comandos de chat que acionam ataques e ações compartilhadas entre Twitch e YouTube.
- Presentes convertidos em ações internas da batalha; o catálogo pode ser configurado no Inspector.
- Interações de live, como likes e follows, conectadas aos sistemas de gameplay correspondentes.
- Simuladores de eventos para testar fluxos durante o desenvolvimento.
- Serviço .NET independente que acompanha o chat do YouTube e envia eventos ao Unity por `stdout`.

## Arquitetura em resumo

```mermaid
flowchart LR
    TikTok[TikTok Live] --> TT[TikTokLiveBridge]
    Twitch[Twitch Live] --> TW[TwitchLiveBridge]
    YouTube[YouTube Live] --> YTS[YouTubeChatService .NET]
    YTS -->|eventos JSON em stdout| YTB[YouTubeLiveBridge]

    TT --> Router[LiveEventRouter]
    TW --> Router
    YTB --> Router

    TW --> Commands[LiveChatCommandProcessor]
    YTB --> Commands
    Commands --> Rules[LiveChatCommandResolver]
    Rules --> Battle[BattleController e sistemas de gameplay]
    TT -->|regras específicas da plataforma| Battle

    TT --> Gifts[GiftReceiver / GiftDatabase]
    TW --> Gifts
    YTB --> Gifts
    Gifts --> Battle
```

`LiveEventRouter` publica eventos normalizados para observação. A execução de comandos e presentes continua explícita nas bridges para preservar o comportamento atual. TikTok mantém regras próprias de chat; Twitch e YouTube compartilham o resolvedor de comandos.

Para os detalhes de responsabilidades, hierarquia da cena e fluxos, consulte [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md).

## Executar localmente

### Requisitos

- Unity `2022.3.62f3`.
- Git LFS para baixar os arquivos de mídia do jogo.
- .NET SDK 10 para compilar o serviço de chat do YouTube.

### Obter e abrir o projeto

```powershell
git lfs install
git clone https://github.com/andremgmoreno/LiveBattleGame.git
cd LiveBattleGame
git lfs pull
```

Abra a pasta raiz no Unity Hub usando a versão registrada em `ProjectSettings/ProjectVersion.txt`. Os arquivos PNG, MP3 e MP4 dentro de `Assets/` usam Git LFS.

### Configurar o serviço do YouTube

1. Copie `Youtube/Service/YouTubeChatService/client_secret.example.json` para `client_secret.json` na mesma pasta e preencha-o com a configuração OAuth local.
2. Compile o serviço:

   ```powershell
   dotnet build Youtube/Service/YouTubeChatService/YouTubeChatService.csproj -c Release
   ```

3. Ative o YouTube no componente `YouTubeLiveBridge` da cena. Por padrão, ele procura o build Release e depois o Debug.

`client_secret.json`, tokens e credenciais de plataforma são locais e ignorados pelo Git. Nunca os inclua em commits ou logs.

## Testes automatizados

Os testes EditMode usam o Unity Test Framework e cobrem filas de ação, cronômetro, eventos de batalha e resolução de comandos. Eles não conectam às plataformas de live.

No Editor, abra **Window > General > Test Runner**, escolha **EditMode** e execute **Run All**. Também é possível rodá-los em batch no Windows:

```powershell
New-Item -ItemType Directory -Force TestResults | Out-Null
& 'C:\Program Files\Unity\Hub\Editor\2022.3.62f3\Editor\Unity.exe' `
  -batchmode -projectPath . -runTests -testPlatform EditMode `
  -testResults TestResults/EditMode.xml -logFile TestResults/unity-test.log
```

Os relatórios ficam em `TestResults/`, pasta ignorada pelo Git. Os testes Unity são executados localmente no Editor. O workflow do serviço .NET continua independente e não precisa de credenciais Unity. O runner Unity usado anteriormente no GitHub Actions exige email e senha da conta Unity; por isso, o projeto não envia essas credenciais nem tenta executar testes Unity remotamente. Veja [docs/GITHUB.md](docs/GITHUB.md).

## Organização do código

| Pasta | Responsabilidade |
| --- | --- |
| `Assets/Scripts/Core/Battle` | Regras puras de fila, ações e cronômetro (`LiveBattleGame.BattleCore`). |
| `Assets/Scripts/Core/Live/Rules` | Resolução pura dos comandos compartilhados (`LiveBattleGame.LiveRules`). |
| `Assets/Scripts/Gameplay` | Batalha, personagens, presentes, interações e apresentação Unity. |
| `Assets/Scripts/TikTok`, `Twitch`, `YouTube` | Adaptadores das plataformas e simuladores. |
| `Youtube/Service/YouTubeChatService` | Processo .NET que recebe o chat do YouTube. |

## Próximos passos técnicos

- Reduzir as responsabilidades concentradas em `BattleController`.
- Avaliar uma política de comandos compartilhada com TikTok sem perder comportamentos específicos da plataforma.
- Ampliar os testes para cenas e fluxos de gameplay em PlayMode.

## Licenças

O código-fonte original em C# nas pastas `Assets/Scripts/`, `Assets/Tests/` e `Youtube/Service/YouTubeChatService/` está sob a licença MIT, permitindo seu uso, modificação e redistribuição com o aviso de copyright. Essa licença **não cobre os assets**. Arte, músicas, efeitos sonoros, cenas, prefabs, demais conteúdos não relacionados a código e as capturas em `docs/images/` são reservados aos respectivos titulares e não podem ser reutilizados sem autorização. Consulte [LICENSE](LICENSE) e [ASSETS-LICENSE.md](ASSETS-LICENSE.md). Pacotes e conteúdos de terceiros seguem suas próprias licenças.
