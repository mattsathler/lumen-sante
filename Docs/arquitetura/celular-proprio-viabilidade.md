# Celular próprio: estudo de viabilidade

**Data:** 13/12/2026. **Status:** estudo atualizado para a primeira fatia sem moldura. Nenhuma compatibilidade visual ingame foi comprovada; o uso de desenho nativo SHVDN para a tela inicial já está em implementação.

## Objetivo e contexto

Apresentar inicialmente somente a tela vertical navegável no canto inferior direito, sem moldura/aparelho. A interface pode crescer para apps e temas, sem precisar emular um sistema operacional real. A prioridade atual é evitar OIV e arquivos extras obrigatórios de instalação.

O projeto usa C#, .NET Framework 4.8, x64 e ScriptHookVDotNet Enhanced API v3. Não há navegador ou backend de texturas dinâmicas integrado. `Plugin.OnTick` já desabilita o controle de abertura do telefone vanilla enquanto há saldo de um médico ativo e o gerenciador está fechado. Isso é bloqueio de entrada, não comprovação de que scripts do jogo nunca abrirão o aparelho.

A [decisão de interfaces próprias](../decisoes/carteira-e-interfaces-proprias.md) autoriza estudar um telefone independente. Desenhar a tela no HUD não implica por si só substituir o objeto 3D na mão, suas animações ou todo o sistema de chamadas do modo história. Em 14/12/2026 o usuário também pediu explicitamente a pose nativa e o prop na mão enquanto a tela própria estiver aberta; isso é uma integração de runtime independente e não muda a tela 2D nem substitui o sistema completo de chamadas.

## Conclusão técnica

O conceito é viável como arquitetura. HTML/CSS/JS é uma opção adequada para interfaces flexíveis e aplicativos editáveis em arquivos, mas falta provar o componente mais difícil: transportar a imagem de um navegador para a renderização do Enhanced, com entrada, desempenho e descarregamento corretos.

A opção de menor complexidade para o plugin atual é desenhar textos e retângulos pelo GTA/SHVDN; essa opção foi escolhida para a primeira tela navegável. Ela atende um telefone simples sem adicionar dependências ou assets, mas não executa HTML nem JS. Não devemos apresentar as duas opções como equivalentes em liberdade de criação.

Recomendação: manter HTML/CSS/JS como candidato se executar aplicativos web for parte central do objetivo. Antes de construir aplicativos completos, realizar uma prova gráfica curta e isolada. Se a prioridade for entregar rapidamente contatos, mensagens e serviços médicos, começar com C# + JSON e aceitar suas limitações de layout.

## Alternativas

| Opção | Arquivos do telefone | Vantagens | Custos e limites |
|---|---|---|---|
| Desenho pelo GTA/SHVDN | JSON, imagens; lógica C# | Menos dependências; usa o caminho de desenho já empregado no plugin | Layout, foco, rolagem, recorte e animações exigem implementação; não é navegador |
| Chromium/CEF offscreen | HTML/CSS/JS e assets | Flexibilidade visual; desenvolvimento no navegador; aplicativos web locais | Runtime nativo, subprocessos, ponte JS/C#, transferência de pixels/texturas e integração gráfica |
| WebView2 | HTML/CSS/JS e assets | Motor web com APIs de integração Windows | Hospedagem por janela/composição não entrega automaticamente uma textura dentro do GTA; exige pesquisa gráfica própria |
| Scaleform | Movies `.gfx`, ActionScript e chamadas C# | Tecnologia de UI do GTA; permite aproveitar movies existentes | Ferramentas e pipeline antigos; não executa HTML/CSS; movies existentes restringem a estrutura |
| Personalizar telefone vanilla | Dados/globais e Scaleform do jogo | Preserva partes do comportamento original | Acoplamento ao jogo e suas versões; não fornece um host web livre |

As classificações de complexidade são avaliação deste estudo, não resultados de benchmark.

### Por que NUI do FiveM não resolve diretamente

A [documentação de NUI](https://docs.fivem.net/docs/scripting-manual/nui-development/full-screen-nui/) mostra páginas HTML e foco integrados ao framework Citizen/FiveM. Esses recursos pertencem à plataforma FiveM. Não estão disponíveis apenas por instalar SHVDN no modo história. Um telefone NUI pode inspirar o frontend, sujeito à licença dos assets, mas sua integração deve ser reescrita.

### O caminho HTML

O [CefSharp OffScreen](https://github.com/cefsharp/CefSharp/blob/master/CefSharp.OffScreen/DefaultRenderHandler.cs) expõe pintura em buffer. Isso demonstra que existe um caminho para obter a imagem da página; não demonstra que o GTA a aceita como textura. A versão do pacote, seus requisitos de runtime, arquitetura, licenças e ciclo de vida precisam ser escolhidos durante a prova.

Fluxo proposto: arquivos web → navegador offscreen → último quadro disponível → backend gráfico → retângulo da tela do telefone → moldura. No sentido inverso: entrada do jogador → coordenadas/foco do telefone → navegador → mensagens de ações → fila C# → execução no tick do jogo.

O [CustomSprite do SHVDN Enhanced](https://github.com/Chiheb-Bacha/ScriptHookVDotNetEnhanced/blob/main/source/scripting_v3/GTA.UI/CustomSprite.cs) fornece desenho de imagens carregadas de arquivo. Não equivale a uma API de atualização contínua de buffer de navegador. Não adotar captura e gravação de PNG a cada frame como solução de produção. O backend pode exigir um componente nativo adicional; sua necessidade e compatibilidade permanecem abertas.

O [WebView2 distingue hospedagem por janela e por composição visual](https://learn.microsoft.com/en-us/microsoft-edge/webview2/concepts/windowed-vs-visual-hosting). Uma janela transparente sobre o jogo pode servir como experimento externo, mas exige lidar com foco, fullscreen, ordem de janelas e captura. Isso não prova renderização dentro do jogo e não deve ser confundido com ela.

### Scaleform e telefone original

A [documentação técnica de Scaleform no GTA](https://docs.fivem.net/docs/scripting-manual/using-scaleform/) descreve GFx e ActionScript 2, com pipeline específico de exportação. É referência sobre a tecnologia do jogo; exemplos FiveM não certificam o carregamento de assets no nosso ambiente Enhanced.

O [iFruitJailbreak](https://github.com/sruckstar/iFruitJailbreak) injeta contatos, SMS e emails no telefone original por manipulação de globais. Pode ser útil para integração com o aparelho vanilla, mas não atende sozinho ao requisito de um sistema próprio carregado de HTML.

## Organização proposta

Exemplo de distribuição, sujeito à escolha do backend:

```text
scripts/LumenSante/Phone/
  phone.json
  system/
    index.html
    styles.css
    shell.js
  apps/
    contacts/
      app.json
      index.js
    messages/
      app.json
      index.js
  assets/
    frame.png
    icons/
```

No caminho simples, substituir os arquivos web por descrições JSON de telas e componentes conhecidos. JSON é dado: incluir um aplicativo com comportamento novo ainda exige um handler C#. Executar JS exige escolher um motor e uma API; não surge automaticamente ao carregar arquivos.

Separar quatro responsabilidades: sessão do telefone (abrir, fechar e aplicativo ativo), apresentação, entrada e serviços do jogo. Manter adaptadores de GTA e recursos gráficos em `Runtime`; estado durável em `Persistence`. Uma interface de apresentação permite experimentar backends sem acoplar contatos ou carteira à tecnologia gráfica, mas não promete portabilidade automática de layouts web para JSON.

O frontend solicita ações tipadas, como `contacts.list`, `navigation.setWaypoint` ou `wallet.getBalance`. C# valida os argumentos e o médico ativo, executa e responde com ID da solicitação. Callbacks do navegador não devem chamar natives diretamente: passam por fila consumida no tick. A carteira e os dados por médico continuam sob autoridade do plugin, sem depender de `localStorage` para o estado oficial.

Para o primeiro experimento, carregar somente arquivos locais conhecidos; não expor execução arbitrária de C#, comandos ou natives ao JS. Não é necessário servidor HTTP remoto ou acesso à internet para esse sistema.

## Comportamento visual e entrada

- Ancorar à direita e embaixo, respeitando proporção da tela, safe zone e escala configurável. A moldura deve manter a proporção; o conteúdo fica contido em sua tela.
- Definir navegação por teclado e controle desde o início: abrir, voltar, confirmar, selecionar e rolar. Mouse pode ser opcional, com conversão de coordenadas para o espaço interno do telefone.
- Capturar apenas controles necessários enquanto aberto. Não bloquear permanentemente movimento, câmera ou pause.
- Fechar ou suspender em situações incompatíveis: troca de médico, gerenciador/criador aberto, morte, cutscene e unload. A política para missões precisa preservar o modo história.
- Separar apresentação e notificações: o celular fechado não precisa repintar continuamente. Notificações podem ser recebidas pela sessão C#.
- Se o backend falhar, liberar controles e recursos, registrar o erro e manter o plugin utilizável.

## Prova mínima recomendada

Isto é uma sequência de investigação, não uma milestone de implementação.

1. Exibir uma moldura e uma tela de teste no canto correto pelo caminho de desenho do GTA. Verificar 16:9, ultrawide, safe zone e escala.
2. Se escolhido HTML, carregar uma página local com relógio, botão e rolagem no host offscreen. Depois mostrar seus quadros dentro do GTA, sem usar janela externa como evidência dessa etapa.
3. Fazer uma ação completa: selecionar contato → evento na fila C# → resposta → atualização da tela. Inicialmente sem alterar estado persistente.
4. Validar teclado/controle, abertura repetida, pause, Alt+Tab, troca de resolução, reload e unload. Conferir liberação de controles, processos e recursos.
5. Medir tempo de frame com telefone fechado, aberto estático e animado, além de memória, latência e estabilidade. Comparar com o mesmo cenário sem o backend; fixar orçamento depois de obter a linha de base.

Só avançar com o backend web após demonstrar renderização real no Enhanced e custo aceitável. Um mockup no navegador valida o design e a interação web, mas não esta integração. Testes ingame continuam pendentes e só podem ser marcados como concluídos após confirmação do usuário.

## Parecer sobre HTML/CSS — pesquisa de 13/12/2026

**Experimento iniciado:** o usuário autorizou experimentar a recomendação de pré-renderização. `assets/phone/index.html` permite navegar por três páginas no navegador; `scripts/Export-PhoneArtwork.ps1` gera o papel de parede transparente a partir de CSS e um ponteiro PNG com Edge headless/System.Drawing. Os dois PNGs são distribuídos com o plugin; C# mantém texto, apps e hit testing. A captura ingame revelou composição de CustomSprite acima do texto/cursor nativos; a arte foi tornada transparente nas áreas de conteúdo e o cursor passou a ser o último sprite. Build Enhanced passou; composição ingame corrigida aguarda nova captura. Este experimento comprova exportação CSS para asset e integração compilada, não DOM/JS dentro do jogo.

**Conclusão:** HTML/CSS é viável para desenvolver a interface, mas um navegador dentro do plugin ainda não é uma opção pronta para produzir a textura do celular no jogo. A maior lacuna é o caminho do quadro renderizado até a UI do GTA, e não a capacidade do navegador de exibir a página.

**Atualização de implementação — 14/12/2026:** a tela existente foi separada em `PlayerPhoneScreen` (sessão/entrada) e `PlayerPhoneRenderer` (layout/apresentação). O renderizador migrou também os textos das páginas para sprites RGBA, removendo recortes que expunham o fundo nativo; HTML/CSS continua apenas na prévia e na exportação de artes.

| Caminho | O que já oferece | Custo/risco para o Lumen Santé |
|---|---|---|
| CEF OffScreen | Pode rodar HTML/CSS/JS sem janela; `OnPaint` entrega buffer BGRA e `OnAcceleratedPaint` pode entregar handle compartilhado D3D11. CefSharp suporta .NET Framework 4.8 e x64. | A API atual do jogo não aceita esses buffers como textura dinâmica. O callback acelerado exige copiar o recurso para uma textura do cliente; seria necessária uma ponte D3D nativa compatível com o renderer do Enhanced. A distribuição completa do CefSharp adiciona cerca de 120 MB e inclui binários do Chromium, subprocesso, dados e recursos; pode ser copiada como pasta sem OIV, mas não é apenas a DLL do plugin. |
| WebView2 | HTML/CSS/JS e composição visual; o Evergreen Runtime é compartilhado e vem no Windows 11, e está presente em grande parte das instalações Windows 10. | O runtime ainda precisa ser detectado e pode precisar de instalação. Composition Controller se integra a DirectComposition/visual tree; isso não fornece por si só uma textura para `CustomSprite`. `CapturePreviewAsync` gera uma captura em stream, não um fluxo de textura contínua. |
| HTML/CSS pré-renderizado para PNG | CSS serve como fonte do layout; o plugin carrega as telas como assets via `CustomSprite`. Mouse, navegação, dados financeiros e texto dinâmico permanecem sob controle C#. | Não executa DOM/JS nem eventos CSS no jogo. Atualizações precisam regenerar imagens; dados dinâmicos continuam como elementos desenhados pelo plugin. |
| Desenho atual SHVDN | Natives de texto/retângulo e `CustomSprite` já estão no projeto, sem navegador embarcado. | Mais trabalho manual para layout e interações do que HTML/CSS. |

O `CustomSprite` do SHVDN carrega textura a partir de um caminho de arquivo (`CreateTexture(path)`) e mantém cache por caminho. Portanto, sobrescrever uma imagem no mesmo caminho não é uma API de atualização de pixels. Criar um PNG e uma textura com nome novo a cada frame evita o cache, mas tende a gerar I/O e acumular texturas; não é um plano aceitável para a tela em movimento.

**Recomendação:** não adicionar CEF/WebView2 ao plugin ainda. Se HTML/CSS for desejado principalmente para compor telas, testar primeiro templates pré-renderizados para PNG, mantendo a lógica e hit testing em C#. Se for requisito executar HTML/CSS/JS ao vivo, fazer uma prova isolada com CEF OffScreen: HTML local, mouse, buffer BGRA e exibição contínua dentro do Enhanced por uma textura atualizável de verdade. O protótipo só passa se também comprovar unload/Reload, nenhum vazamento, custo de frame/memória aceitável e distribuição manual revisada. Não decidir pelo mock no navegador nem por janela sobreposta ao jogo.

Fontes técnicas consultadas: [CefSharp](https://cefsharp.github.io/) e sua [documentação de OffScreen/OnPaint](https://github.com/cefsharp/CefSharp/blob/master/CefSharp.OffScreen/DefaultRenderHandler.cs); [redistribuição do CefSharp](https://github.com/cefsharp/CefSharp/wiki/Output-files-description-table-%28Redistribution%29); [CustomSprite do SHVDN](https://github.com/scripthookvdotnet/scripthookvdotnet/blob/main/source/scripting_v3/GTA.UI/CustomSprite.cs); [renderização WebView2 com composição](https://learn.microsoft.com/en-us/microsoft-edge/webview2/concepts/overview-features-apis); [distribuição do WebView2 Runtime](https://learn.microsoft.com/en-us/microsoft-edge/webview2/concepts/distribution).

## Decisões ainda abertas

O requisito principal é liberdade para escrever aplicativos HTML/JS ou apenas facilidade para editar conteúdo e temas? O telefone usará mouse ou navegação semelhante à do GTA? Deve haver aparelho 3D na mão? As funções antigas, como câmera e chamadas do modo história, serão necessárias? Essas escolhas mudam o custo, mas não impedem a primeira prova gráfica.
