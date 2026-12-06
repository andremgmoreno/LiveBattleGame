# Preparação do GitHub

## Workflows

- `YouTube Chat Service` restaura e compila o serviço .NET em Release quando seus arquivos mudam, em pull requests e sob demanda.
- Dependabot verifica semanalmente atualizações das GitHub Actions e dos pacotes NuGet do serviço.

Os testes Unity EditMode são executados localmente pelo Unity Test Runner. O workflow remoto Unity foi removido para não exigir email e senha da conta Unity como secrets do GitHub. A partir da versão `v4.1.0`, o GameCI Unity Test Runner declara essas duas credenciais como obrigatórias; não configuramos esse job no repositório. Consulte as [notas de versão do GameCI](https://github.com/game-ci/unity-test-runner/releases) para a mudança de ativação.

## Assets grandes e Git LFS

Os PNGs, MP3s e MP4s em `Assets/` usam Git LFS, inclusive arquivos fora de `Assets/Art`. Instale o Git LFS e execute `git lfs install` antes de clonar ou adicionar arquivos; depois do clone, use `git lfs pull` se os arquivos aparecerem como ponteiros.

O uso de Git LFS tem cotas próprias de armazenamento e tráfego. Confira a [documentação de cobrança do GitHub LFS](https://docs.github.com/en/billing/concepts/product-billing/git-lfs) antes de aumentar o acervo ou compartilhar o repositório amplamente.

## Testes Unity

Execute os testes EditMode no Editor em **Window > General > Test Runner > EditMode > Run All**. Para evitar armazenar email e senha da conta Unity no GitHub, não há workflow remoto para os testes Unity. O workflow do serviço .NET não usa credenciais Unity; a compilação não inicia OAuth nem conecta a uma live.

Os testes EditMode não iniciam integrações de live. O serviço YouTube também não usa OAuth durante a compilação. `client_secret.json`, tokens e credenciais Twitch ficam locais e são excluídos pelo `.gitignore`.

## Antes do primeiro envio

1. Confira se `client_secret.json`, tokens, builds e pastas de cache não aparecem entre os arquivos preparados para commit.
2. Depois que os workflows disponíveis passarem, configure a proteção da branch `main` para exigir os checks necessários antes de aceitar pull requests.
3. Decida se o repositório será público ou privado e mantenha os avisos das licenças dos pacotes de terceiros. A licença MIT cobre apenas o código C# original; os assets têm direitos reservados conforme `ASSETS-LICENSE.md`.
