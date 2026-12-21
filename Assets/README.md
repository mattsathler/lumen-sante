# Assets

Arquivos de arte e dados distribuídos pelo plugin ou usados para produzi-los.

- `branding/`: logo do Lumen Santé e fontes de identidade. O build mantém a logo em `LumenSante/assets/logo.png` no pacote.
- `lshp/`: padrões iniciais de uniforme por função e modelo.
- `material-icons/`: PNGs derivados, com licença e fonte registradas ao lado.
- `phone/`: papel de parede, ícones, cabeçalhos e dados visuais dos apps do telefone. `phone/README.md` explica o experimento HTML/CSS e a exportação.

O `LumenSante.csproj` declara explicitamente quais arquivos são empacotados. Artes de origem e arquivos de documentação não entram automaticamente no pacote.
