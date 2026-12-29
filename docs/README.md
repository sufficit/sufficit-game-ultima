# Documentação do Ultima
[Object contact, boot prints and effect switches — 24 December](activities/202612241242-graphics-contact-prints-and-switches.md) · [Holding 60 fps — 24 December](activities/202612240328-hold-60-fps.md) · [Lighter fog — 24 December](activities/202612240102-lighter-fog.md) · [Dynamic resolution reaches the canvas — 24 December](activities/202612240026-dynamic-resolution-canvas.md) · [Dynamic resolution target — 23 December](activities/202612232250-dynamic-resolution-target.md) · [Automatic performance reports — 23 December](activities/202612231926-automatic-performance-reports.md) · [Output pass fog steps — 23 December](activities/202612232159-output-pass-fog-steps.md) · [Stand-in body and snow line — 22 December](activities/202612221538-stand-in-body-and-snow-line.md) · [Scene pixel budget — 21 December](activities/202612212208-scene-pixel-budget.md) · [A jump press just after walking off a ledge — 21 December](activities/202612212133-jump-after-walking-off-a-ledge.md) · [Gamedev skills read against the engine — 21 December](activities/202612210825-gamedev-skills-engine-review.md) · [Lantern light by the peak of its pool — 21 December](activities/202612210400-lantern-light-peak-and-short-posts.md) · [Scene sun and lantern light — 19 December](activities/202612191005-graphics-scene-sun-and-lantern-light.md) · [Default renderer switched — 18 December](activities/202612182019-graphics-default-renderer.md) · [Graphics migration checkpoint — 12 December](activities/202612121005-ultima-session-handoff.md)
## Jogar

- [Guia do jogador](USAGE-JOGO.md) — controles, coleta, Guardiã e multiplayer. [Touch action wheel](activities/202612012200-touch-action-wheel.md). [Scene cast](activities/202612020330-scene-cast.md). [Skinned cast](activities/202612022036-skinned-scene-cast.md). [Cast hair and eyewear](activities/202612022248-cast-hair-and-eyewear.md). [Handoff 2026-12-02](activities/202612021900-handoff-avatar-carry-wheel-cast.md).
- [Desktop packages for Linux and Windows](USAGE-DESKTOP.md) · [Desktop presentation benchmark](USAGE-DESKTOP-BENCHMARK.md).
- [NPC dialogue guide](USAGE-DIALOGUE.md) — conversation topics and how to extend them. [First garden mission](activities/202612230850-first-garden-mission.md).
- [Environments and mission API guide](USAGE-ENVIRONMENTS.md).
- [Edições, relógio e clima](USAGE-MUNDO.md) — Oficina do mundo e tempo local. [Garden excavation geology](activities/202612022347-garden-excavation.md).

## Contribuir

- [Visão do jogo](../PROJECT.md) — objetivo e estado atual do protótipo. [Session handoff](activities/202612041950-ultima-session-handoff.md) (supersedes [the 03:23 one](activities/202612040323-ultima-session-handoff.md)).
- [Design da interface](../DESIGN.md) e [arquitetura em C# e WebAssembly](../ARCHITECTURE.md).
- [API do jardim](USAGE-API-JARDIM.md), [janelas e diagnósticos](USAGE-JANELAS.md) e [animações](USAGE-ANIMACOES.md). [Table edge stance](activities/202612021924-table-edge-balance.md).
- [Characters API](USAGE-API-CHARACTERS.md) — read and update the owning character’s body profile.
- [Player UUID decision](../decisions/player-uuid-v4.md) · [Lantern light calibration decision](../decisions/lantern-light-calibration.md) · [Jump press buffer and frame budget decision](../decisions/jump-buffer-and-frame-budget.md) · [Ledge jump decision](../decisions/ledge-jump.md) · [Scene pixel budget decision](../decisions/scene-pixel-budget.md) · [Stand-in body decision](../decisions/stand-in-body.md) · [Snow line decision](../decisions/snow-line.md).
- [Decisões históricas](../decisions/) — input, visual e API.

## Planos ativos (`PLAN-*.md`)
Cada frente de trabalho tem um plano próprio. Um plano permanece aberto enquanto houver pendências; ao concluir o escopo inteiro ele é convertido em [atividade](activities/) (veja o [AGENTS.md](../AGENTS.md)).

- [Genius local no Ultima](PLAN-GENIUS-LOCAL.md) — integração da Guardiã com sessões e inferência local.
- [LLM tool qualification](PLAN-LLM-TOOL-QUALIFICATION.md).
- [Guardian local tool generalization](PLAN-GUARDIAN-LOCAL-GENERALIZATION.md).
- [Selective terrain quality](activities/202611302210-selective-terrain-quality.md).
- [Terrain visual fidelity](activities/202611302232-terrain-visual-fidelity.md).
- [JavaScript logic to C#](activities/202611302218-js-to-csharp.md).
- Player motion and clothing: [review](activities/202611302200-player-motion-and-clothing-review.md),
  [hip vault](activities/202611302330-walking-hip-vault.md), [heel-off](activities/202612010030-heel-off.md),
  [hip lead](activities/202612010130-hip-lead.md), [first step](activities/202612010330-first-step-from-rest.md),
  [run and jump arms](activities/202612010430-run-and-jump-arms.md), [scarf and hem](activities/202612010530-scarf-and-hem.md),
  [run flight](activities/202612010630-run-flight.md), [toes through boots](activities/202612010800-toes-through-boots.md), [garment fit](activities/202612010930-garment-fit.md), [avatar skin and eyes](activities/202612011700-avatar-skin-and-eyes.md), [hair and colours](activities/202612011900-avatar-hair-and-colours.md), [cloth surface](activities/202612012000-avatar-cloth-surface.md), [complexions](activities/202612012100-avatar-complexions.md).
- [Standard rendering fluidity](activities/202611302124-standard-rendering-fluidity.md).
- [Guardian turn recovery](activities/202612022059-guardian-turn-recovery.md).
- [Guardian storage acknowledgment recovery](activities/202612010041-guardian-commit-ack.md).
- [Dirt path material and footsteps](activities/202611301530-dirt-path-effects.md).
- [Visible boot prints](activities/202611301610-dirt-print-visibility.md).
- [Boot impressions in mud](activities/202611301618-mud-tracks.md).
- [Subtle dirt impressions](activities/202611301705-dirt-track-relief.md).
- [Lighter, configurable footstep dust](activities/202611301722-dust-parameters.md).
- [Airborne player momentum](activities/202611301743-airborne-momentum.md).
- [Input and vitality calibrated jump power](activities/202611301805-jump-power.md).
- [Moving jumps and terrain grade](activities/202611301841-jump-approach.md).
- [Camera-prioritized vegetation work](activities/202611302030-vegetation-visibility.md).
- [Garden light coverage](activities/202611292148-garden-light-coverage.md).
- [Guardian light power](activities/202611292131-guardian-light-power.md).
- [Guardian terrain context](activities/202611292116-guardian-terrain-context.md).
- [Guardian on Sufficit AI](activities/202611292105-guardian-sufficit-ai.md).
- [Player movement follow-up](PLAN-PLAYER-MOVEMENT-FOLLOWUP.md).
- [Player poses](PLAN-PLAYER-POSES.md) and [floor descents](activities/202612030034-floor-descent.md).
- [Carry garden objects](activities/202612010945-carry-garden-objects.md), [object mass and carrying effort](activities/202612011016-carry-object-mass.md), [root ball](activities/202612011130-root-ball.md), [grip and regrowth](activities/202612011400-carry-grip-and-regrowth.md), [shared carried objects](activities/202612011530-shared-carried-objects.md), [backend rollout](activities/202612012300-relocate-backend-on-run.md), [drag heavy objects](activities/202612020210-drag-heavy-objects.md), [push heavy objects](activities/202612021501-push-heavy-objects.md) · [Palm contact](activities/202612021547-ground-load-palm-contact.md) · [Contact-driven pivot](activities/202612021634-contact-driven-ground-pivot.md) · [Frame timing](activities/202612021646-contact-pivot-frame-timing.md) · [Garden draw interval budget](activities/202612031205-garden-draw-interval-budget.md)
- [Chromium swap backpressure](activities/202612041631-chromium-swap-backpressure.md) · [Graphics near-lawn parity](activities/202612041820-graphics-lawn-parity.md) · [Grounded Graphics grass](activities/202612041651-graphics-grass-roots.md) · [Graphics display cadence](activities/202612041547-graphics-display-cadence.md) · [Desktop benchmark and parallel Pages validation](activities/202612041529-desktop-benchmark-parallel-pages.md) · [Game rendering with Sufficit.Graphics](PLAN-GRAPHICS-RENDERER.md) · [Graphics 1.0.132 adoption](activities/202612041410-graphics-132.md) · [Inactive material texture profile](activities/202612041301-inactive-texture-profile.md) · [Standard opaque pass profile](activities/202612041241-opaque-pass-profile.md) · [Directional fog filter budget](activities/202612041218-fog-tap-budget.md) · [Bounded queue during play](activities/202612041208-fog-play-queue.md) · [Headed compositor trace](activities/202612041156-fog-headed-trace.md) · [Sustained fog frame pacing](activities/202612040453-fog-sustained-pacing.md) · [Thin shadow validation](activities/202612040445-fog-thin-shadow-validation.md) · [Fog shadow sampling](activities/202612040439-fog-shadow-sampling.md) · [Daytime output pass](activities/202612040430-daytime-output-pass.md) · [Graphics input parity](activities/202612040422-graphics-input-parity.md) · [Graphics camera parity](activities/202612040410-graphics-camera-parity.md); [spike and hosting](activities/202612011700-graphics-renderer-spike-and-hosting.md) concluded, [placements and props](activities/202612020330-graphics-renderer-placements-and-props.md) delivered so far, [terrain](activities/202612041900-graphics-renderer-terrain.md) delivered so far, [player avatar](activities/202612041945-graphics-player-avatar.md).
- [Full-density cast hair in Sufficit.Graphics](activities/202612040247-graphics-cast-strands.md). [Office hair fidelity across renderers](activities/202612040301-graphics-hair-fidelity.md). [Coily groom comparison](activities/202612040314-coily-groom-comparison.md). [Coily fibre look development](activities/202612040320-coily-fiber-lookdev.md). [Renderer parity and Standard frame pacing](activities/202612040310-graphics-renderer-parity.md). [Photo-referenced coily hair](activities/202612040329-coily-photoreference.md). [Coily strand coverage](activities/202612040338-coily-strand-coverage.md). [Analytic hair coverage](activities/202612040403-analytic-hair-coverage.md).
- [Remaining JavaScript to C#](PLAN-JS-REMAINDER.md). [One game, several mechanics](PLAN-ONE-GAME-MECHANICS.md). [Blender compatibility](PLAN-BLENDER.md). [Modelling props with Sculta](USAGE-SCULTA.md).

As quatro frentes históricas estão registradas nas atividades de entrega.

- [OffscreenCanvas com fallback na thread principal](activities/202611220130-motor-worker-offscreen.md)
- [Cache OPFS de assets preparados](activities/202611212050-cache-opfs-preparados.md)
- [Decisões dos NPCs em C#](activities/202611220040-ia-npcs-decisoes.md)
- [Upload amortizado de modelos](activities/202611212030-upload-amortizado-modelos.md)

Futuros (bom ter na manga):

- [PLAN-MOB-BRAIN.md](PLAN-MOB-BRAIN.md) — IA determinística de criaturas
  (MobBrain): percepção, perseguição, ataque e retorno decididos sobre
  snapshot; proposta com o mapeamento do código concluído (checkpoint 1), ainda
  sem implementação.

Os registros preservam as referências técnicas do estudo do lineage-rust e
as medições de cada entrega.

## Atividades (`activities/`)

- [Contact-pivot release gate](activities/202612031357-contact-pivot-release-gate.md).
- [Player balance through turns](activities/202612010851-player-turn-balance.md).

- [Relaxed crouching hands](activities/202612010042-relaxed-crouching-hands.md).

- [Advanced live graphics controls](activities/202612010010-advanced-graphics-controls.md).

- [Live graphics controls](activities/202611302328-live-graphics-controls.md).

- [Preserve leaf shape during shrub contact](activities/202611301501-shrub-contact-leaf-shape.md).

- [Garden shrub leaf textures](activities/202611301453-shrub-leaf-textures.md).

- [Guardian tool receipts](activities/202611301442-guardian-tool-receipts.md).

- [Character contact with garden shrubs](activities/202611301435-shrub-character-contact.md).

- [Natural garden shrubs](activities/202611301423-natural-garden-shrubs.md).

- [Anchor lawn blades to the rendered terrain](activities/202611301401-lawn-ground-anchors.md).

- [Lawn density and foot pressure](activities/202611301339-lawn-foot-pressure.md).

- [Continuous garden lawn coverage](activities/202611301258-continuous-lawn-coverage.md).

- [Short lawn grass trial](activities/202611301246-short-lawn-grass.md).

- [Grass model quality](activities/202611301211-grass-model-quality.md).

- [Directional surface flow](activities/202611301158-directional-surface-flow.md).

- [Scenery detail by viewing distance](activities/202611301145-scenery-distance-detail.md).

- [Streamed garden grass](activities/202611301123-streamed-grass.md).

- [Network recovery during startup](activities/202611301105-network-startup-recovery.md).

- [Leaf motion under wind](activities/202611301058-leaf-motion.md).

- [Directional canopy response](activities/202611301046-directional-canopy.md).

- [Character motion in C#](activities/202611301037-character-motion-csharp.md).
- [Lantern render response](activities/202611301034-lantern-render-response.md).
\n- [Garden wind field](activities/202611301027-garden-wind-field.md).

- [Lantern switch hitch](activities/202611301027-lantern-switch-hitch.md).

- [Lantern interaction](activities/202611292211-lantern-interaction.md).

- [Lantern activation](activities/202611292202-lantern-activation.md).

- [Player movement response](activities/202611291910-player-movement-response.md).
- [Landing on authored furniture](activities/202611291536-authored-platform-landing.md).
- [Office planter collision](activities/202611291520-office-planter-collision.md).
- [Humanoid rig and terrain contact](activities/202611291511-humanoid-rig-terrain-contact.md).
- [Guardian named light colors](activities/202611281549-guardian-light-colors.md).

- [Data-driven local Guardian instructions](activities/202611281538-guardian-instruction-profile.md).

- [Guardian measurement and verified edit](activities/202611281517-guardian-quantity-receipt.md).

- [Guardian garden quantity clarification](activities/202611281508-guardian-garden-quantity.md).

- [C# file structure](activities/202611281323-csharp-file-structure.md).

- [Shared NPC conversation lifecycle](activities/202611281309-harness-turn-lifecycle.md).

- [AI Harness 0.1.1 and MIT-0](activities/202611281251-ai-harness-mit-0.md).

- [Portable desktop packages](activities/202611271849-desktop-packages.md).

- [Persistent player UUID](activities/202611271833-player-uuid.md).

- [One Genius conversation per player and NPC](activities/202611271822-npc-genius-conversations.md).

- [Guardian continuity with embedded Genius](activities/202611271756-guardian-continuity.md).

- [Open-ended Guardian scene tools](activities/202611271615-guardian-scene-tools.md).

- [Guardian confirmation and follow-up context](activities/202611271602-guardian-confirmation.md).

- [Guardian quality telemetry](activities/202611271554-guardian-quality-telemetry.md).

- [LFM2.5 CPU option](activities/202611271530-lfm-cpu-option.md).

- [Background Guardian turns](activities/202611271520-guardian-background.md).

- [Guardian CPU model matrix](activities/202611271424-guardian-cpu-model-matrix.md).

- [Lightweight CPU model qualification](activities/202611271400-lightweight-cpu-model.md).

- [Economy graphics for integrated GPUs](activities/202611271043-economy-graphics.md).

- [Browser resource budget](activities/202611271032-browser-resource-budget.md).

- [Default humanoid, outfits and player postures](activities/202611280022-player-outfits-postures.md)
- [Authored humanoid walk and resting pose](activities/202611280917-authored-humanoid-locomotion.md)
- [Relaxed resting pose and elbow swing](activities/202611280942-relaxed-player-motion.md)
- [Segment mass and player balance](activities/202611280955-player-balance.md)
- [Walking clearance and ankle pendulum](activities/202611281303-walking-ankle-pendulum.md)
- [Player physics from Sufficit.Graphics.Physics](activities/202611291922-graphics-physics-package.md)
- [Migration from Python to .NET](activities/202611291127-python-to-dotnet.md)
- [Independent garment motion](activities/202611291110-independent-garment-motion.md)
- [Long-sleeve outfit previews](activities/202611290109-outfit-previews.md)
- [Body-fitted lightweight shirt](activities/202611290054-body-fitted-shirt.md)
- [Sleeve silhouette trial](activities/202611281623-sleeve-silhouette-trial.md)
- [Correct the shirt in the lowered-arm pose](activities/202611281613-shirt-pose-corrective.md)
- [Toigo T-shirt on the player avatar](activities/202611281603-toigo-shirt.md)
- [Reduced cotton shirt volume](activities/202611281524-reduced-cotton-shirt-volume.md)
- [Sewn cotton shirt for the player avatar](activities/202611281507-sewn-cotton-shirt.md)
- [Layered player clothing](activities/202611281327-layered-player-clothing.md)
- [Humanoid rig diagram](activities/202611270857-humanoid-rig-diagram.md)
- [Garden edits driven by model contracts](activities/202611270052-garden-model-contracts.md)
- [Guardian native CPU tool pilot](activities/202611270028-guardian-cpu-tools.md)
- [Apply height-only requests to garden lanterns](activities/202611270007-guardian-lantern-height.md)
- [Preserve Guardian requests through failed turns](activities/202611262354-guardian-reported-turns.md)
- [Characters API on Sufficit Run](activities/202611262336-characters-api-sufficit-run.md)

- [Shared room presence across environments](activities/202611261701-shared-environment-presence.md)
- [Characters API and real Genius inference](activities/202611261650-characters-api-and-genius-inference.md)
- [Ultima test suite repair](activities/202611261519-test-suite-repair.md)
- [File-size checks in the native test suites](activities/202611261458-native-file-size-tests.md)
- [Repository line limit and inline documentation](activities/202611261150-file-line-limit.md)
- [Independent humanoid proportions](activities/202611261105-humanoid-proportions.md)
- [Humanoid body profiles](activities/202611261057-humanoid-body-profiles.md)
- [Humanoid customization research](activities/202611261015-humanoid-parameter-research.md)
- [Modal windows keep the focus and isolate the game behind them](activities/202611260927-modal-window-focus-and-safe-area.md)
- [One engine for the garden and office](activities/202611260005-one-engine-environments.md)
- [Foot support during aimed locomotion](activities/202611252331-player-support-balance.md)
- [Expanded camera zoom and group framing](activities/202611252319-camera-zoom-and-group-framing.md)
- [Fine scroll adjustment for the close camera](activities/202611252304-close-camera-zoom.md)
- [Close third-person camera](activities/202611252119-close-camera.md)
- [Keyboard movement and camera look](activities/202611252057-keyboard-look.md)
- [Shared articulated player](activities/202611252051-shared-player-rig.md)

- [Camera perspectives in the garden and interiors](activities/202611252041-camera-perspectives.md)

- [Full-viewport office and third-person player view](activities/202611252033-interior-player-view.md)

- [Walkable office interior](activities/202611252024-walkable-office.md)

- [Hosted mission API rollout](activities/202611252005-mission-api-rollout.md)

- [Data-driven environments and missions](activities/202611251942-environment-missions.md)

- [Authored NPC dialogue topics](activities/202611251914-npc-dialogue.md)

- [Entrada de teclado, toque e gamepad](activities/202611251906-entrada-multidispositivo.md).

- [Atualização da documentação do Ultima](activities/202611251852-documentacao-do-jogo.md)

- [Índice espacial da câmera e medição de desempenho](activities/202611251845-indice-de-colisao-da-camera.md)

- [Estabilização vertical da câmera](activities/202611251826-estabilizacao-da-camera.md)

- [Plugin de memória da Guardiã no navegador](activities/202611251430-plugin-memoria-navegador.md)
- [Migração dos testes de mobile e de registro de conversas para C#](activities/202611251151-testes-mobile-e-dialogo-csharp.md)

- [Migração dos testes de integração do servidor para C#](activities/202611250333-testes-integracao-servidor-csharp.md)

- [Conversa com histórico e relatos de diagnóstico](activities/202611250122-conversa-e-diagnosticos.md)

- [Personalização de modelos por instância](activities/202611250007-personalizacao-modelos.md)

- [Luminárias paramétricas da Guardiã](activities/202611242347-luminarias-parametricas.md)

- [Posição e preferências locais](activities/202611242338-posicao-preferencias-locais.md)

- [Ação de iluminar o jardim](activities/202611242258-iluminar-jardim.md)

- [Reconhecimento da IA local pela Guardiã](activities/202611242244-reconhecimento-ia-guardia.md)

- [Controles de IA na conversa da Guardiã](activities/202611242216-guardia-controles-ia.md)

- [Migração do teste de serviços do navegador para C#](activities/202611242209-testes-servicos-navegador-csharp.md)

- [Migração dos testes de janelas e HUD para C#](activities/202611242159-testes-janelas-hud-csharp.md)

- [Migração dos testes de multidão e avatares para C#](activities/202611242149-testes-multidao-avatares-csharp.md)

- [Migração dos testes de túnel, histórico e gráficos para C#](activities/202611241834-testes-tunel-historico-graficos-csharp.md)

- [Guardiã e API do jardim](activities/202611241828-guardia-api-jardim.md)

- [Migração dos testes de câmera e terreno para C#](activities/202611241813-testes-camera-terreno-csharp.md)

- [Migração dos testes de passo, relógio e mochila para C#](activities/202611241803-testes-e2e-csharp.md)

- [Migração do teste de colisão do mundo para C#](activities/202611241746-colisao-e2e-csharp.md)

- [Sincronização horária do relógio GMT](activities/202611241733-sincronizacao-horaria.md)

- [Integração da virada à primeira passada](activities/202611241724-giro-e-passada-integrados.md)

- [Inversão do jogador no próprio eixo](activities/202611241713-giro-no-proprio-eixo.md)

- [Equilíbrio do jogador ao parar](activities/202611241654-equilibrio-ao-parar.md)

- [Relógio GMT, céu de Greenwich e perfis de clima](activities/202611241645-relogio-ceu-clima.md)

- [Estabilidade da postura em repouso](activities/202611241631-postura-em-repouso.md)

- [Alinhamento do joelho na inversão de marcha](activities/202611241621-joelho-na-inversao.md)

- [Resposta articulada ao contato](activities/202611241603-contatos-articulados.md)

- [Não sobreposição dos corpos durante a animação](activities/202611241300-nao-sobreposicao-dos-corpos.md)

- [Contato junto à silhueta](activities/202611241249-colisao-junto-as-malhas.md)

- [Contato corporal e tropeço](activities/202611241236-contato-de-personagens.md)

- [Alinhamento da marcha ao mudar de direção](activities/202611241221-alinhamento-da-marcha.md)

- [Progressão da passada e coordenação dos braços](activities/202611241150-progressao-da-passada.md)

- [Apoio mundial dos pés do jogador](activities/202611241138-apoio-mundial-dos-pes.md)

- [Marcha e base anatômica dos personagens](activities/202611241125-anatomia-e-marcha.md)

- [Visibilidade dos avatares remotos distantes](activities/202611241114-visibilidade-avatares-remotos.md)

- [Sombras dos avatares remotos por distância](activities/202611241105-sombras-avatares-remotos.md)

- [Desempenho dos avatares remotos em C#](activities/202611241052-desempenho-avatares-remotos.md)

- [Consultas volumétricas em C#](activities/202611241032-consultas-volumetricas-csharp.md)

- [Movimento de NPC e avatares remotos em C#](activities/202611241023-movimento-npc-remotos-csharp.md)

- [Preparação do cenário em C#](activities/202611240032-preparacao-cenario-csharp.md)

- [Auditoria dos planos e recuperação do cache de malhas](activities/202611240018-auditoria-planos-e-cache-do-terreno.md)

- [Paleta do terreno em C#](activities/202611240008-paleta-terreno-csharp.md)

- [Câmera e animação por quadro em C#](activities/202611232346-camera-animacao-csharp.md)

- [Simulação do jogador em C# no navegador](activities/202611232327-simulacao-csharp-navegador.md)

- [Publicação do backend no Sufficit Run](activities/202611232303-publicacao-do-backend-no-run.md)

- [Mundo expansível](activities/202611232303-mundo-expansivel.md)

- [Persistência do mundo](activities/202611232303-persistencia-do-mundo.md)

- [Catálogo de modelos do mundo](activities/202611232303-catalogo-de-modelos-do-mundo.md)

- [Oficina, corredores e perfil Cinemático](activities/202611232159-oficina-volumes-e-graficos.md)

- [Multidões esqueléticas](activities/202611232144-multidoes-esqueleticas.md)

- [Marcas da animação](activities/202611232144-marcas-da-animacao.md)

- [Diálogo e Diário em JSON](activities/202611232127-janelas-declarativas.md)

- [Câmera e streaming do terreno](activities/202611232122-camera-e-streaming.md)

- [Terreno em C# WebAssembly](activities/202611231906-terreno-csharp-wasm.md)

- [Curvas nas bordas das escavações](activities/202611231851-relevo-escavado-sem-v.md)

- [Emendas naturais no terreno](activities/202611231831-emendas-do-terreno.md)

- [Migração de serviços JavaScript para C#](activities/202611231825-migracao-js-para-csharp.md)

- [Movimento e expressão dos personagens](activities/202611231810-expressao-dos-personagens.md)

- [Destaque do alvo de coleta](activities/202611231755-mira-de-coleta.md)

- [Precisão dos cliques e escavação em camadas](activities/202611231736-precisao-e-camadas-da-coleta.md)

- [Apoio dos pés em troncos baixos](activities/202611231730-apoio-nos-troncos.md)

- [Mochila e coleta de recursos](activities/202611231722-mochila-e-coleta.md)

- [Passo articulado sobre obstáculos baixos](activities/202611231701-passo-articulado-sobre-obstaculos.md)

- [Colisão do jogador e inspeção de objetos](activities/202611231650-colisao-e-interacao-com-objetos.md)

- [Texturas de grama e terra, luz, vento e chuva](activities/202611231639-grama-terra-e-clima.md)

- [Oficina do mundo dentro do Painel do jogo](activities/202611231606-oficina-no-painel.md)

- [Estilos da Sufficit.Blazor.UI nos menus](activities/202611231448-estilos-sufficit-blazor-ui-nos-menus.md)

- [Correção do poço e acabamento do terreno](activities/202611231402-acabamento-do-terreno.md)

- [Correção da renderização do terreno](activities/202611231348-renderizacao-do-terreno.md)

- [Conflitos de movimento no harness mobile](activities/202611231306-conflitos-do-harness-mobile.md)

Documentos de atividade (`AAAAMMDDHHMM-slug.md`) registram frentes concluídas:
investigação, alterações e validação com evidências. São gravadas quando o
escopo inteiro de um plano é concluído.

[Garment fit and fabric appearance](activities/202611291904-fabric-appearance.md).

[Garment reactions to movement and weather](activities/202611291922-garment-reactions.md).

[Ultima backend AI preset](activities/202611291948-ultima-backend-ai-preset.md).

[Sufficit Graphics renderer preview](activities/202611292013-sufficit-graphics-preview.md).

[Model preview WebGL fallback](activities/202611292026-graphics-webgl-fallback.md).

[Blazor startup recovery](activities/202611292034-blazor-startup-recovery.md).

[Preview foliage visibility](activities/202611292044-foliage-preview.md).

[Model preview light direction](activities/202611292110-preview-light-direction.md).

[Composable model preview effects](activities/202611292122-preview-weather.md).

[Model preview inspector](activities/202611292114-model-preview-inspector.md).

[Leaf motion and rain contact](activities/202611292137-canopy-weather.md).

[Canopy weather in the garden](activities/202611292200-garden-canopy.md).

[Wind on distant garden canopies](activities/202611292211-distant-wind.md).

[Arm clearance in player poses](activities/202611292228-arm-clearance.md).

[World radar and conditions HUD](activities/202611301010-world-hud.md).
