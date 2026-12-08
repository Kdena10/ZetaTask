# Zeta Task

Gravador de macros para Windows: grava o mouse e o teclado e reproduz tudo do mesmo jeito.
Leve (um único `.exe` de ~110 KB), sem instalação e sem dependências além do .NET Framework 4 que já vem no Windows.

*Macro recorder for Windows — records mouse and keyboard and plays them back. English and Spanish are built in (Settings → Language).*

## Recursos

- **F8** grava / para · **F9** reproduz / para (funciona com a janela minimizada)
- **Velocidade** de 0,25x a 100x e **repetições** (1x até ∞) — barra deslizante com botões − / +, clique, arrastar ou rodinha do mouse
- **Código de compartilhamento**: cada gravação vira um texto `ZT1-…`; quem colar o código recebe a mesma gravação (botão *Colar código*, Ctrl+V ou arrastar o texto para a janela)
- **Biblioteca**: as gravações são salvas automaticamente em `Documentos\Zeta Task` (arquivos `.zdm`)
- **Gerar EXE**: cria um executável que reproduz a macro sozinho ao abrir
- **Modo compacto**: uma barra pequena só com gravar, reproduzir, velocidade e repetições
- Contagem regressiva antes de gravar, encurtar pausas longas, minimizar durante a reprodução, sempre no topo
- Idiomas: Português, English, Español
- Suporte a vários monitores e telas com escala (DPI)

## Como usar

1. Baixe o `ZetaTask.exe` na página de [Releases](../../releases) e abra.
2. Aperte **F8** (ou *Gravar*), faça o que quiser repetir e aperte **F8** de novo.
3. Escolha a velocidade e as repetições e aperte **F9** (ou *Reproduzir*). **F9** para a qualquer momento.

> As posições do mouse são da tela de quem gravou. Para compartilhar uma gravação, use a mesma resolução e o mesmo layout de janelas.
> Gravações com muito movimento de mouse geram códigos longos; para elas, desligue *Gravar movimento do mouse* ou envie o arquivo `.zdm`.

## Compilar

Não precisa de Visual Studio — o compilador C# vem com o Windows:

```powershell
powershell -ExecutionPolicy Bypass -File .\src\build.ps1
```

O `ZetaTask.exe` é gerado na raiz do projeto. Use `-Output <caminho>` para gerar em outro lugar.

## Estrutura

| Arquivo | Conteúdo |
|---|---|
| `src/Core.cs` | Gravação (hooks de mouse/teclado), reprodução (`SendInput`) e formato `.zdm` |
| `src/ShareCode.cs` | Código de compartilhamento `ZT1-` (varints + Deflate + Base64 URL) |
| `src/MainForm.cs` | Janela principal, biblioteca, ajustes e geração de EXE |
| `src/Widgets.cs` | Botões, barras deslizantes, seletor de idioma e janela de colar código |
| `src/Controls.cs` | Tema, ícones e interruptores |
| `src/Gfx.cs` | Paleta, logotipo e sons |
| `src/Lang.cs` | Textos em PT / EN / ES |
