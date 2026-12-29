# Edições e catálogos do mundo

## Desfazer pinceladas

Na Oficina do mundo, abra **Esculpir o terreno**. Depois de o servidor
confirmar uma edição, **Desfazer edição** remove a última pincelada
confirmada nesta sessão. Em grutas e passagens, a reversão remove
o lote inteiro, incluindo a pintura produzida pelo pincel.
Outras pinceladas na mesma posição continuam no mundo.

O servidor atribui um campo `edit` ao gravar um lote de superfície. O
comando `{"action":"undo_surface","edit":"e…"}` aceita o identificador
de uma edição da sessão autenticada. O journal mantém o lote e a
reversão. O replay materializa somente as edições em vigor. Os
clientes atualizam o mapa quando recebem `world_edited`. Edições
legadas, que não possuem dono de sessão, permanecem no mapa.

## Corredores curvos

Quando o servidor anuncia suporte a volumes, **Corredor curvo** fica disponível
na Oficina. Clique na entrada, no ponto da curva e na saída. O mesher em
C# WebAssembly resolve as faces do volume em uma grade de 0,50 m. A camada
externa do terreno e o piso subterrâneo são selecionados pela altura do
personagem. O corredor inteiro é desfeito em uma única ação.

A API `tunnel` aceita de três a oito pontos e 60 m de comprimento total.
O raio fica entre 1,8 e 3 m. Cada ponto indica a altura da superfície
escolhida. O servidor deriva os pontos internos abaixo dela e registra
toda a trajetória como um lote no journal.

## Objetos carregados

Um objeto do cenário solto no chão passa a valer para todos os jogadores.
Ao soltar, o jogo envia
`{"action":"relocate","id":"scenery:…","asset":"flora.mushroom","x":…,"y":…,"z":…,"rot":…}`.
O servidor aceita objetos espalhados do cenário, a até 6 m do personagem, e
guarda um registro por objeto: a posição mais recente substitui a anterior.

Uma planta arrancada envia também `hollow`, com a posição e o raio do solo
exposto. O servidor mantém o primeiro `hollow` do objeto e grava a hora em
que a planta saiu. A grama fecha o solo exposto da borda para o centro:
7 dias sem mudança e depois 2,5 cm por semana.

Sem conexão com o servidor do jogo, o objeto muda de lugar só nesta sessão.

## Catálogo de cada instalação

| Variável | Efeito |
| --- | --- |
| `ULTIMA_DATA_DIR` | Raiz gravável do mapa e dos assets. |
| `ULTIMA_WORLD_ID` | Identificador opcional de instalação. Mapa e assets são gravados sob `worlds/<id>/` na raiz. Sem valor, continua usando o caminho histórico. |
| `ULTIMA_UPLOAD_SHA256_ALLOWLIST` | Lista de hashes SHA-256 de GLBs aceitos por upload. Separe por vírgula, espaço ou linha. Ausente mantém o fluxo de upload anterior. |
| `ULTIMA_BASE_GARDEN` | `off` inicia um mundo novo vazio. Sem valor, um mundo sem nenhuma alteração recebe uma vez o jardim base de `app/BaseGarden.cs`; mundos já alterados ficam como estão. `replace` apaga, uma única vez e sem backup, os objetos, edições, tiles e obras com centro a até 30 m de (0,-12) e planta o jardim ali; o resto do mundo fica. |
| `ULTIMA_ASSET_GC_DAYS` | Liga a coleta dos GLBs órfãos com a idade mínima configurada, a partir de sete dias. |

Uma instalação serve um mundo. Para hospedar outro, use a instância
que aponta para o respectivo diretório. A lista de uploads por SHA-256
vale para os arquivos enviados por jogadores. Os modelos gerados
continuam no fluxo de geração do servidor.

A coleta roda na subida do servidor e a cada 24 horas quando configurada.
Ela verifica o catálogo gravado e só remove arquivos de nomes gerados pelo
servidor, fora do catálogo e após o prazo de retenção. Um catálogo ausente,
parcial ou ilegível interrompe a limpeza.

## Relógio, céu e clima

Abra **Painel do jogo → Tempo e clima**. O primeiro relógio mostra
GMT, referência do mundo. O segundo mostra a mesma data e hora no
fuso local. O jogo usa o fuso do navegador no modo automático.
Para escolher outro fuso, busque pelo nome da localidade
(por exemplo, `London` ou `Sao Paulo`). Limpar o campo restaura
o modo automático. A seleção fica salva no navegador e acompanha
as regras de horário de verão do fuso escolhido.

O ciclo tem duração real e começa com a data e a hora UTC do
equipamento. Ao abrir o jogo e a cada hora, o cliente consulta
`/v1/worlds/ultima/time` no servidor do Ultima. Se a API ficar
indisponível, o relógio segue contando a partir da última sincronização.
Na primeira visita sem acesso à API, vale o UTC do equipamento.
O céu é calculado para Greenwich. A latitude fixa determina o
trajeto do Sol ao longo do ano e a duração do dia. A fase da Lua
é aproximada e exibida com a fração iluminada. O fuso local muda
apenas a leitura do horário.

O painel permite escolher céu limpo, nublado, neblina, chuva e
chuva forte. Durante esta etapa, o clima selecionado vale para a
cena do jogador e fica salvo no mesmo navegador.

## Garden footstep dust

The browser console controls dust on exposed garden dirt through
`game.dust.get()`, `game.dust.set(options)`, and `game.dust.reset()`.
Changes apply to the next emissions and persist in the same browser.

| Parameter | Default | Range | Meaning |
| --- | ---: | ---: | --- |
| `intensity` | 0.42 | 0–1 | Opacity multiplier. Zero stops new dust emissions. |
| `spread` | 0.38 | 0–1.5 m | Scatter radius around the contact. Wider scatter also increases lateral drift. |
| `variation` | 0.65 | 0–1 | Variation in emission count, placement, lift, opacity and lifetime. |

```js
game.dust.set({ intensity: 0.3, spread: 0.55, variation: 0.8 });
```

The setter merges supplied parameters into the current settings. Out-of-range
numbers are clamped and invalid values are ignored. The local wind field
carries the dust, and wet ground continues to suppress it.

## Validação

Com o servidor em Release, execute
`dotnet run --project tests/ServerIntegration -c Release`.
O teste sobe o servidor em portas efêmeras com diretórios temporários e cobre
persistência do mundo, catálogo de assets, jardim e relatos de diagnóstico.
O cenário `world-undo` da suíte C# usa dois clientes em worker para
verificar alterações e reversões nas malhas. Para rodá-lo, suba o
servidor Release com um diretório de dados descartável e use seu endereço
HTTP em `ULTIMA_API`.

```bash
ULTIMA_SITE=https://sufficit.github.io/sufficit-game-ultima/ \
ULTIMA_API=http://127.0.0.1:8090 \
dotnet run --project tests/WorldCollisionE2E -c Release -- world-undo
```
