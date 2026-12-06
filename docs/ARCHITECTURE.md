# Arquitetura

## Visão geral

LiveBattleGame é um jogo Unity 2D orientado a eventos. Integrações de live recebem dados externos, convertem esses dados para o formato usado pelo jogo e acionam os componentes de gameplay.

```text
TikTok ─┐
Twitch ─┼─> bridges de plataforma ─> LiveEventRouter ─> sistemas interessados
YouTube┘              │
                      ├─> comandos de chat ─> LiveChatCommandProcessor
                      └─> presentes ─> GiftReceiver ─> GiftDatabase ─> BattleController
```

O serviço do YouTube roda como processo .NET separado. Ele escreve eventos JSON prefixados com `EVENT|` em stdout; `YouTubeLiveBridge` lê a saída e adapta os eventos ao jogo.

## Responsabilidades

| Área | Componentes | Responsabilidade |
| --- | --- | --- |
| Integração | `TikTokLiveBridge`, `TwitchLiveBridge`, `YouTubeLiveBridge` | Conectar à plataforma, interpretar seu formato e publicar eventos normalizados. |
| Eventos | `LiveEvent`, `LiveEventRouter`, `LivePlatform`, `LiveEventType` | Transportar eventos de live sem acoplar consumidores ao protocolo de cada plataforma. |
| Comandos | `LiveChatCommandProcessor` | Converter comandos compartilhados do chat em ataques, seleção visual de time e presentes internos. |
| Políticas puras | `BattleActionQueueSelector`, `BattleCountdown`, `LiveChatCommandResolver` | Selecionar ações por prioridade, manter o estado do cronômetro e interpretar comandos compartilhados sem dependência do ciclo de vida Unity. |
| Presentes | `GiftReceiver`, `GiftDatabase`, `GiftDefinition`, `GiftEvent` | Validar o ID, resolver equipe/ação/pontos e entregar o presente ao fluxo de batalha. O catálogo pode ser editado no Inspector; a lista padrão é usada quando a configuração está vazia. |
| Gameplay | `BattleController`, `CharacterEngine` e engines de interação | Executar batalha, personagens, animações e respostas visuais/sonoras. |
| Serviço externo | `Youtube/Service/YouTubeChatService` | Autenticar na API do YouTube, acompanhar uma live e emitir eventos para o Unity. |

## Pastas de scripts

```text
Assets/Scripts/
├── Core/
│   ├── Battle/       # ações, estado, fila e cronômetro (assembly puro)
│   └── Live/
│       ├── Rules/    # interpretação pura de comandos (assembly puro)
│       └──           # eventos e roteador Unity (assembly principal)
├── Gameplay/
│   ├── Battle/       # coordenação da batalha e arena
│   ├── Characters/   # personagens e lutadores
│   ├── Gifts/        # catálogo e execução de presentes
│   ├── Interactions/ # likes, follows, ranking e seleção de time
│   └── Presentation/ # áudio e adaptação de janela
├── TikTok/
├── Twitch/
└── YouTube/
```

Os `.meta` dos scripts foram mantidos durante a reorganização. Assim, os GUIDs usados pelas cenas e prefabs continuam iguais mesmo que o caminho do arquivo mude.

## Hierarquia da cena Main

```text
Main
├── Live Integrations
│   ├── LiveEventRouter
│   ├── YouTubeLiveManager
│   ├── TwitchLiveManager
│   ├── TwitchOAuthManager
│   ├── TikTokLiveManager
│   └── TwitchEventSubClient
├── Gameplay Systems
│   ├── ArenaEngine
│   ├── IdleInteractionEngine
│   ├── BattleSoundEngine
│   ├── CharacterEngine
│   ├── AudioEngine
│   ├── LikeBattleEngine
│   └── FollowInteractionEngine
├── Development Simulators
│   ├── TikTokGiftSimulator
│   ├── YouTubeLiveSimulator
│   └── TwitchLiveSimulator
├── Canvas / GiftCanvas / IdleCanvas
├── Game
├── Main Camera
├── VictoryFireworks
└── VictoryVideoPlayer
```

Os três objetos organizadores usam transforms vazios em origem, escala 1 e rotação neutra. Os transforms locais dos 16 objetos agrupados foram preservados; os filhos existentes de `AudioEngine` e `IdleInteractionEngine` continuam ligados a eles. Objetos visuais e canvases não foram reparentados.

## Fluxos principais

### Evento de plataforma

1. A bridge recebe a mensagem da plataforma ou do simulador.
2. A bridge cria um `LiveEvent` com plataforma, tipo, usuário e dados opcionais.
3. `LiveEventRouter.Publish` notifica os consumidores inscritos.
4. Eventos de chat que representam comandos também passam pelo `LiveChatCommandProcessor`.

O roteador é um canal de observação. A execução de comandos e a recepção de presentes continuam explícitas nas bridges para manter compatibilidade com o comportamento atual.

Nas filas de batalha, `BattleController` fornece a prioridade de cada ação. `BattleActionQueueSelector` remove a ação mais prioritária e preserva a ordem FIFO em caso de empate. `BattleCountdown` guarda o estado do cronômetro; o ciclo Unity atualiza esse estado e trata o término.

### Presente

1. A integração converte o presente externo para um `giftId` interno.
2. `GiftReceiver.ReceiveGift` rejeita IDs vazios e quantidades não positivas.
3. `GiftDatabase` resolve equipe, ação e pontos.
4. A interface mostra a quantidade de presentes e o `BattleController` recebe um `GiftEvent` em lote.

### Comandos compartilhados de Twitch e YouTube

`LiveChatCommandResolver` pertence ao assembly puro `LiveBattleGame.LiveRules`, que depende de `LiveBattleGame.BattleCore` e não referencia Unity. Ele interpreta os comandos sem objetos de gameplay e devolve o lado do ataque ou o ID interno do presente. `LiveChatCommandProcessor` permanece na camada de integração Unity e executa os efeitos usando referências injetadas:

- O comando configurado no personagem esquerdo ou direito enfileira um ataque forte e atualiza os sistemas opcionais de like/time.
- `!heroi` seguido do comando do personagem gera o presente interno de fatality correspondente.
- `!ultimate` seguido do comando gera o presente interno de ultimate correspondente.

TikTok mantém seu interpretador próprio porque usa regras e gatilhos específicos da integração. Se as regras convergirem, a mesma política pode ser extraída sem alterar a recepção de eventos da plataforma.

## Configuração local

- A versão do Unity está em `ProjectSettings/ProjectVersion.txt`.
- O serviço de chat requer o .NET SDK definido em `Youtube/Service/YouTubeChatService/YouTubeChatService.csproj`.
- `YouTubeLiveBridge` procura o serviço em `Youtube/Service/YouTubeChatService`, relativo à raiz Unity. Use os campos do componente apenas para substituir os caminhos padrão.
- No `GiftDatabase`, preencha `Configured Gifts` para substituir o catálogo padrão. Cada entrada associa um ID externo/interno a nome, equipe, ação e pontos; IDs vazios e duplicados são ignorados com aviso no Console.
- `client_secret.json` e a pasta local de tokens OAuth não devem ser compartilhados nem versionados.
- Referências de `MonoBehaviour` e objetos de cena são serializadas pelo Unity. Renomear ou mover esses scripts pode quebrar cenas, prefabs ou referências de componentes; mantenha os `.meta` estáveis e confira as cenas ao reorganizar arquivos.

## Diretrizes para mudanças

1. Bridges fazem adaptação de protocolo; não devem duplicar regras de batalha.
2. Regras compartilhadas ficam em `Core` e recebem dependências por parâmetros, evitando buscas globais na cena.
3. Eventos mantêm dados da plataforma na borda e usam os enums/eventos internos no gameplay.
4. Componentes Unity continuam responsáveis por ciclo de vida e referências de cena; lógica pura nova deve ser extraída sem transformar toda a base em uma reescrita.
5. `BattleCountdown` guarda somente estado de tempo. `BattleController` continua responsável por `Time.deltaTime`, interface e resposta ao término.
6. Credenciais, tokens e arquivos de build são locais. Configurações necessárias para executar o projeto devem ser descritas sem incluir segredos.

## Próximas etapas de arquitetura

Esta refatoração é incremental. O código atual ainda tem áreas grandes e configurações de gameplay embutidas. Para as próximas etapas:

1. Quebrar `BattleController` em coordenador de estados, fila de ações e apresentação da batalha, mantendo sua API pública enquanto as cenas são migradas. Ele continua concentrando muita lógica e precisa de uma etapa própria com validação no Editor.
2. Evoluir a lista serializada do `GiftDatabase` para um `ScriptableObject` compartilhável se surgirem múltiplos perfis de balanceamento ou reutilização entre cenas.
3. Definir um contrato comum de comandos para TikTok, Twitch e YouTube, preservando diferenças de protocolo e comportamento. TikTok ainda interpreta comandos diretamente na bridge.
4. Continuar separando políticas independentes de Unity das classes `MonoBehaviour` e ampliar testes para regras de presentes e fluxos de integração.
5. Executar os workflows no GitHub após configurar o segredo `UNITY_LICENSE`; revisar a licença e os direitos dos assets antes de tornar o repositório público.
