# Experimento HTML/CSS do celular

A prévia inclui a moldura externa, a ilha central e três botões decorativos. A exportação omite esses elementos porque o plugin desenha a moldura em C# junto ao papel de parede. A área útil permanece em 360 × 700.

Abra `index.html` em um navegador para revisar a composição 360 × 700 e abrir/voltar do único app disponível, Maze Bank. A prévia usa `wallpaper.png` diretamente; o horário e a data usam o relógio local do computador.

`wallpaper.png` é a arte de origem mantida pelo usuário. `mazebank.png` é a logo fornecida para o ícone único da Home e o cartão decorativo; `mazebank_header.png` é a versão horizontal usada no cabeçalho do app. `scripts/Export-PhoneArtwork.ps1` não altera essas artes: gera `status-icons.png`, `cursor.png` e as camadas 360 × 700 do wallpaper. Os overlays preservam o wallpaper inteiro; o renderizador C# desenha o ícone Maze Bank, textos dinâmicos, extrato e indicador inferior sobre essas camadas. O relógio e a data da Home são gerados ao vivo em C#; dock e atalhos de apps de exemplo foram removidos.

O HTML/CSS serve para a prévia e para gerar camadas estáticas; o plugin mantém páginas, relógio, entradas, dados e hit testing em C#. Não há navegador no runtime, OIV, CEF ou WebView2.
