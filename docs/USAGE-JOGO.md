# Guia do jogador

Abra o [Ultima](https://sufficit.github.io/sufficit-game-ultima/) no navegador.
Explore a clareira e siga as dicas de interação que aparecem quando você se
aproxima de um personagem ou objeto.

O jogo usa WebGPU. Em navegadores sem WebGPU (ou sem aceleração de hardware),
ele reabre sozinho com o renderizador anterior, em WebGL. Para usar esse
renderizador de propósito, abra o jogo com `?renderer=babylon` no endereço.

## Controles

| Ação | Teclado e mouse | Controle | Toque |
| --- | --- | --- | --- |
| Andar | WASD | Analógico esquerdo ou direcional | Analógico esquerdo na tela |
| Correr | Shift enquanto anda | Analógico esquerdo até o fim | Analógico esquerdo até o fim |
| Pular | Espaço | X / □ | Botão Pular |
| Agachar, rastejar, deitar ou sentar | C, X, Z ou F | | Roda **Ações** |
| Dançar | G | Y / △ | Roda **Ações** |
| Fazer um gesto | H | LB / L1 | Roda **Ações** |
| Ajustar a câmera | Setas direcionais ou arrastar com o mouse | Analógico direito | Analógico direito na tela |
| Aproximar ou afastar | Roda do mouse | | |
| Conversar ou examinar | E | A / ✕ | Botão A |
| Fechar o diálogo | Esc | B / ○ | Botão B |

No toque, o botão **Ações** abre uma roda com Pegar, Dançar, Gesto, Sentar,
Deitar, Rastejar e Agachar. Segure o botão, arraste na direção da ação e solte.
Soltar sem arrastar depois de segurar cancela. Um toque rápido deixa a roda
aberta: toque na ação, ou fora da roda para fechar. As ações ficam sempre na
mesma posição.

Para empurrar um tronco, aproxime-se e clique ou toque nele. Você também pode
segurá-lo com **R** ou **Pegar**. Avance para empurrar e recue para puxar.
Para mudar o apoio das mãos, ande de lado ou toque em outro ponto do mesmo
tronco. O tronco fica parado durante a troca. Use **R** ou **Pegar** para soltar.

O pulo tem preparação: o personagem flexiona as pernas por um décimo de
segundo, sobe com os braços à frente e dobra os joelhos ao pousar. Espaço
também levanta o personagem deitado, sentado ou caído. Apertar Espaço um
instante antes de tocar o chão também vale: o pulo sai na aterrissagem. Se ele sair
de uma beirada, apertar Espaço logo em seguida, até um décimo de segundo, ainda faz
o pulo, direto de onde ele estiver caindo.

Agachado, o personagem inclina o tronco e solta os braços como numa
animação capturada, também ao andar agachado. G liga e desliga a dança.
H alterna os gestos: braços cruzados, falando, sim e não, depois volta ao
normal. Andar ou pular encerra a dança e o gesto.

Na coleta, o personagem se curva para colher e se ajoelha para cavar.
Deitado, Z ou Espaço o fazem sentar e levantar antes de voltar a andar.

## Primeira missão

O cartão **Um canteiro para a clareira** mostra o próximo passo:

1. Converse com a Guardiã e escolha **Posso ajudar no jardim?**.
2. Use **Coletar** no cartão e recolha 3 objetos. Solo e água não contam.
3. Use **Plantar flores** e clique ou toque no chão. Este passo precisa do
   servidor do jogo, porque as flores ficam no mundo de todos.
4. Volte à Guardiã e escolha **Plantei as flores.** para receber o
   **Broche da Guardiã**, que fica na mochila.

O progresso fica salvo neste navegador.

## Camera views

Press **V**, click the mouse wheel, press the controller's right stick
(**R3**), or use **Painel → Alternar câmera** to cycle through the views.

- **Elevated orbit** follows the current character from above for exploration
  and a wider view of the surroundings.
- **First person** puts the camera at the current character's eye level.
- **Close third person** follows behind the character. Move the mouse to aim
  and scroll to adjust the distance from **1.85 m to 3.80 m**. The default is
  **2.15 m**. **Esc** releases the pointer. Click the scene or cycle back to
  the close view to resume. An obstacle can bring the camera closer.

Current controls apply to one character at a time. The planned group mode
uses the elevated view to frame and command up to five characters. The two
closer views focus on the active member for direct control.
[Camera framing and control scope](../decisions/camera-framing-and-control-scope.md)

As dicas de interação acompanham o último controle usado. Ao mudar de aba ou
focar um campo de texto, as teclas de movimento são soltas. Feche um diálogo
com Esc ou B mesmo com o campo de mensagem em foco.

A câmera acompanha a altura do terreno e recua quando um obstáculo fica
entre ela e o personagem. Use a órbita para olhar em volta em um caminho
estreito ou em um túnel.

## Graphics settings

Open **Painel → Gráficos**. On small screens, use the ☰ menu to find the
panel. The sliders apply when released and the browser saves their values.
Select **Restaurar ajustes** to restore the defaults.

**Resolução da cena** in automatic mode keeps the native sharpness while the view fits
the Standard budget of 1280 × 720 device pixels, and lowers it above that, as the
Babylon.js scene does. A chosen percentage is a share of the native resolution on every
screen.

The default Sufficit.Graphics scene has one switch per effect. **Resolução dinâmica**
lowers the resolution when needed to hold 60 FPS. **Efeitos** has fog, lantern light,
bloom, boot prints, grass and wind; shadows are under **Iluminação e sombras**. These
apply at once. **Desempenho** has the light fog (fewer samples), the economical shadows
(distant ones update less often) and MSAA; press **Recarregar para aplicar** after
changing them. The panels below belong to the Babylon.js scene.

- **Terreno e vegetação** sets grass density, the two grass viewing ranges,
  and the detail distance of vegetation.
- **Sombras e oclusão** separates projected shadow strength, map resolution,
  filtering, and contact occlusion (SSAO). The distance and cascade settings
  apply when the Cinematic cascaded shadow map is available.
- **Efeitos e suavização** sets FXAA, supported MSAA levels, bloom, sharpness,
  depth of field, PBR environment lighting, and rain particle density.
  The rain density slider changes only visual particles.

Use **Perfil de inicialização** to select a profile or choose simplified or
PBR model materials. Press **Recarregar para aplicar** to rebuild the
graphics context and materials. Other slider changes apply in the scene
without a reload. The graphics hardware limits available antialiasing and
shadow map sizes.

## Coletar e modificar o jardim

1. Abra **Painel → Mochila → Coletar**.
2. Aponte para um objeto ou trecho de solo próximo. O destaque indica o alvo.
   Clique ou toque para coletar.
3. Consulte os recursos acumulados na **Mochila**. Use **Parar coleta** para
   voltar à exploração.

A **Oficina do mundo** reúne ferramentas para escavar, pintar e posicionar
objetos. Para gravar uma edição no mapa compartilhado, conecte-se à API
do jogo. [Edições do mundo](USAGE-MUNDO.md)

## Conversar com a Guardiã

Approach the Guardian and use the conversation action. Enter what you want
to discuss or change. The window supports typing, dictation, and read-aloud
where the browser supports them. The Journal keeps earlier replies.

- Enable a supported AI model to converse in your browser. The first use may
  download model weights.
- The Guardian can inspect placed objects and propose changes when connected
  to the shared world. Review the proposal before confirming the edit.
- The `/lembrar` and `/memórias` commands manage local notes.
  [Guardian memory](USAGE-API-JARDIM.md#memória-da-guardiã-no-navegador)
- Use **Reportar erro** to send a diagnostic. The game displays a report ID
  when the server accepts it. [Diagnostic data](USAGE-JANELAS.md#relato-de-erro)

## Jogar junto ou explorar sozinho

No **Painel → Multiplayer e voz**, use **Copiar convite** para compartilhar
o endereço da sala. Os jogadores que abrem o mesmo convite podem se encontrar
e conversar. Ative o microfone no painel para usar a voz.

Para explorar com o mundo compartilhado e o multiplayer desativados,
abra o jogo com `?live=0&rede=0`. A mochila e o histórico local ficam no
navegador. A conexão pode ser necessária para carregar os arquivos do jogo e
dos modelos de IA.

Em **Painel → Tempo e clima**, veja a hora GMT e a hora local, escolha o fuso
e ajuste o clima da sua cena. [Relógio, céu e clima](USAGE-MUNDO.md#relógio-céu-e-clima)
