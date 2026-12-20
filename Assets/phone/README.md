# Experimento HTML/CSS do celular

A prévia HTML inclui a moldura externa, a ilha central e três botões decorativos. O fluxo HTML de exemplo continua demonstrando o Maze Bank; no runtime C#, Ride4U e ULSA têm renderização e ciclo de app próprios. A exportação omite moldura e ilha porque o plugin desenha a moldura em C# junto ao papel de parede. A área útil permanece em 360 × 700.

Abra `index.html` em um navegador para revisar a composição 360 × 700 e abrir/voltar do único app disponível, Maze Bank. A prévia usa `wallpaper.png` diretamente; o horário e a data usam o relógio local do computador.

`wallpaper.png` é a arte de origem mantida pelo usuário. `mazebank.png`, `ulsa_logo.png` e `ride4u_logo.png` são logos quadradas para os ícones da Home; `mazebank_header.png`, `ulsa_header.png` e `ride4u_header.png` são wordmarks horizontais para os cabeçalhos dos apps. A logo Ride4U com mapa e moldura laranja foi renomeada para `ride4u_logo.png`; a arte com swooshes metálicos e transparência foi renomeada para `ride4u_header.png`. Os desenhos originais foram preservados: os arquivos já tinham proporções e canais de cor adequados aos dois usos. `scripts/Export-PhoneArtwork.ps1` não altera essas artes: gera `status-icons.png`, `cursor.png` e as camadas 360 × 700 do wallpaper. Os overlays preservam o wallpaper inteiro; os renderizadores C# compõem ícones e dados dinâmicos sobre as camadas. O relógio e a data da Home são gerados ao vivo em C#; dock e atalhos de apps de exemplo foram removidos.

O HTML/CSS serve para a prévia e para gerar camadas estáticas; o plugin mantém páginas, relógio, entradas, dados e hit testing em C#. Não há navegador no runtime, OIV, CEF ou WebView2.
