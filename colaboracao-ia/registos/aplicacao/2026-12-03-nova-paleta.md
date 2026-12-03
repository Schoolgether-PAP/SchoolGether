# 2026-12-03 — Nova paleta de cores (clara e escura)

- Autor humano / ferramenta de IA: equipa SchoolGether / Claude Code
- Ramo e commit de base: `feature/aplicacao-maui`
- Pedido / objetivo: trocar as cores da app para a paleta roxo/lilás/verde, com versão escura.
- Estado: concluído (falta verificar visualmente)
- PR, se existir: o mesmo do ramo `feature/aplicacao-maui`

## Alterações e razão

Paleta pedida: roxo escuro `#503465`, roxo médio `#9475B5`, lilás claro `#D9C7EB`, verde suave `#AACE91` e verde escuro `#63903B`.

| Uso | Tema claro | Tema escuro |
|---|---|---|
| Botões e marca | `#503465` | `#D9C7EB`, com texto `#24182F` |
| Destaques (progresso, ligações) | `#63903B` | `#AACE91` |
| Chips | `#D9C7EB` | — |
| Fundo da página | `#F8F5FB` | `#17111D` |
| Cartões | branco | `#221A2B` |
| Texto | `#2E1F3B` | `#EEE7F5` |

O cabeçalho usa um degradê de `#503465` para `#6B4A87`, com o avatar em lilás e contorno verde suave. Os cinzentos passaram a ter um tom arroxeado. O ícone e o ecrã de abertura usam o fundo `#EFE7F6`. As cores dos ícones do menu e das notas ficaram iguais, porque servem para distinguir categorias.

Correção: `values-night/styles.xml` não tinha a correção da barra de separadores. Por isso a app fechava no modo escuro do Android. Agora tem a mesma correção do tema claro.

## Ficheiros

- `aplicacao/schoolgether/Resources/Styles/Colors.xaml` — paleta clara e escura.
- `aplicacao/schoolgether/Resources/Styles/Styles.xaml` — sombra dos cartões.
- `aplicacao/schoolgether/Controls/AppHeader.xaml` — cabeçalho.
- `aplicacao/schoolgether/Models/LivroItem.cs` — cor de capa.
- `aplicacao/schoolgether/Platforms/Android/Resources/values/colors.xml` — cores do sistema Android.
- `aplicacao/schoolgether/Platforms/Android/Resources/values-night/styles.xml` — correção no modo escuro.
- `aplicacao/schoolgether/schoolgether.csproj` — fundo do ícone e do ecrã de abertura.

## Verificação

- `dotnet build -f net10.0-android`: sem erros.
- Não executado: verificação visual no emulador, porque estava desligado, e versão Windows.

## Limitações, falhas e trabalho pendente

O contraste foi escolhido com cuidado, mas não foi medido no ecrã. O `#9475B5` ainda não é usado como cor principal, porque o texto branco por cima dele tem pouco contraste.

## Integração e publicação

Enviado para `feature/aplicacao-maui`. Revisão, integração e publicação: não realizado.

## Próximo passo

Abrir a app nos temas claro e escuro e confirmar que tudo se lê bem.

## Atualização — verificação visual e barra de estado

- Emulador Android, temas claro e escuro: cabeçalho, chips, cartões e texto legíveis. A app não fechou no modo escuro, por isso a correção do `values-night` funcionou.
- Encontrado: no tema claro, os ícones da barra de estado (hora, bateria) ficavam brancos sobre fundo claro. A Shell repõe essa cor.
- Corrigido: `MainActivity.AjustarBarraDeEstado()` escolhe ícones escuros no tema claro e claros no escuro. É chamado ao ganhar o foco, ao mudar de tema e depois de cada navegação da Shell (`AppShell.xaml.cs`). No emulador, a barra fica legível no tema claro.
- Ficheiros: `aplicacao/schoolgether/Platforms/Android/MainActivity.cs`, `aplicacao/schoolgether/AppShell.xaml.cs`.
- Não executado: versão Windows.
