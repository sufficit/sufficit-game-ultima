# Ultima

Jogo de exploração 3D de código aberto. O cliente executa C# no navegador
com **Blazor WebAssembly** e renderiza o mundo com **Sufficit.Graphics** (WebGPU),
com saída para **Babylon.js** onde falta WebGPU. A API
em **ASP.NET Core** oferece sessões e persistência no mundo compartilhado.

- [Jogar no GitHub Pages](https://sufficit.github.io/sufficit-game-ultima/)
- [Guia do jogador](docs/USAGE-JOGO.md)
- [Desktop packages for Linux and Windows](docs/USAGE-DESKTOP.md)
- [Visão do jogo](PROJECT.md)
- [Design e uso da Sufficit.Blazor.UI](DESIGN.md)
- [Arquitetura e evolução do C# no cliente](ARCHITECTURE.md)
- [Licença MIT](LICENSE)

## Publicação

O GitHub Pages publica o cliente a cada push em `main`. O workflow compila
os modelos e o terreno, prepara o catálogo de assets e publica o Blazor
WebAssembly. A API tem implantação própria no Sufficit Run.
[Workflow do GitHub Pages](.github/workflows/pages.yml) · [Configuração da API](app.json)

## API e conteúdo do mundo

A API fornece o mapa compartilhado, comandos, catálogo de assets e conteúdo
atualizável, como falas da Guardiã e avisos. O jogo inicia sem a API e usa o
conteúdo embutido quando o conteúdo remoto está indisponível. Use `?live=0`
para desativar a conexão com o mundo compartilhado.
[Uso do mundo](docs/USAGE-MUNDO.md) ·
[Saúde da API](https://w-5bee2eba74174628a92a487c6a938f9b.run.sufficit.com.br/health)

## Como rodar localmente

Requisitos:

- SDK do .NET 10 (`dotnet --version` deve mostrar 10.x);
- Workload `wasm-tools` para compilar o módulo do worker;
- Navegador com WebGL (qualquer navegador moderno).

Passos:

```bash
dotnet workload install wasm-tools
bash scripts/build-models.sh
bash scripts/build-assets.sh
bash scripts/build-terrain.sh   # "" -p:UltimaAot=true compila o motor com AOT, como no Pages
cd src
dotnet run
```

O comando acima inicia o servidor de desenvolvimento do Blazor WebAssembly.
Abra no navegador o endereço que aparece no terminal.
Com os artefatos já preparados, para servir o build estático execute na raiz
do repositório:

```bash
dotnet publish src/Ultima.csproj -c Release -o publish
dotnet run --project tools/Ultima.Tools -c Release -- serve publish/wwwroot --port 8080
# abra http://localhost:8080
```

O Sufficit.Graphics desenha a cena em um worker de renderização (WebGPU).
Quando o Babylon.js é o renderizador escolhido, ele é carregado de CDN com
versão fixada; o fallback na thread principal verifica a integridade do
script com SRI.
[Inicialização do cliente](src/wwwroot/js/game.js)

Set `ULTIMA_CHROMIUM` to an installed Chromium executable for the voice
agent, or install the browser with the Playwright script built by Ultima.Tools.
Run `dotnet run --project tools/Ultima.Tools -c Release -- help` for the agent,
asset and qualification commands.

The agent CLI can exercise a disposable API and the voice agent can join a
WebRTC room using the published game's signaling client.

```bash
dotnet run --project tools/Ultima.Tools -c Release -- agent --api http://127.0.0.1:8123
dotnet run --project tools/Ultima.Tools -c Release -- voice-agent \
  --site http://127.0.0.1:8080 --api http://127.0.0.1:8123 --room jardim
```

## Controles

Veja teclado, mouse, controle e toque no [guia do jogador](docs/USAGE-JOGO.md#controles).

O parâmetro `?crowd=100` ou `?crowd=300` ativa a demonstração local de
multidões esqueléticas para medir animação, LOD e culling.

## Estrutura

| Diretório | Conteúdo |
| --- | --- |
| [src/](src) | Cliente Blazor WebAssembly, interface e integração com Sufficit.Graphics e Babylon.js |
| [engine/Ultima.Terrain/](engine/Ultima.Terrain) | Geração de terreno em C# para WebAssembly |
| [models/](models) | Pacotes de modelos 3D em C# |
| [app/](app) | API em ASP.NET Core e conteúdo remoto |
| [tools/](tools) | .NET tools for agents, benchmarks and character assets |
| [tests/](tests) | Testes de regras, integração e navegador |
| [docs/](docs/README.md) | Guias, planos e histórico de atividades |
