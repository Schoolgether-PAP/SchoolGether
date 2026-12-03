# 2026-12-03 — Manuais com páginas no catálogo da Biblioteca

- Autor humano / ferramenta de IA: equipa SchoolGether / Claude Code
- Ramo e commit de base: `feature/aplicacao-maui`
- Pedido / objetivo: o catálogo deve ter conteúdo que explique a matéria de cada disciplina, com páginas, para não ficar vazio.
- Estado: concluído
- PR, se existir: o mesmo do ramo `feature/aplicacao-maui`

## Alterações e razão

Os livros do catálogo tinham só título e capa. Agora cada disciplina tem um manual com 2 ou 3 capítulos. Cada página tem explicação, uma caixa «💡 A reter» e, quando faz sentido, um exemplo (código em fundo escuro, com letra de largura fixa). Cada capítulo acaba com um desafio de escolha múltipla.

Manuais (10): Programação (C#), Bases de Dados, Redes, Matemática Discreta, Matemática A (funções), Português, Inglês, Gestão, Acessibilidade Digital e Guia da PAP. Cobrem todas as disciplinas das turmas da demonstração.

- **Índice do manual** (`Manual`): capa em degradê roxo com a barra de progresso e os botões «Começar», «Continuar» ou «Ler outra vez». Lista os capítulos e as páginas, com ✅ nas páginas lidas, e tem o botão do desafio de cada capítulo.
- **Leitor** (`ManualLeitor`):
  - botões Anterior e Seguinte, ou deslizar o dedo para mudar de página, com animação;
  - contador «2 / 4» e barra de progresso;
  - no fim de cada capítulo, propõe o desafio, e no fim do manual dá os parabéns.
- **Progresso:** as páginas lidas, a última página e os desafios feitos ficam guardados no dispositivo, por conta (chave com hash do email).
- **Catálogo:** os livros novos são acrescentados à base SQLite local, também em instalações antigas, sem apagar os livros dos docentes. Cada cartão mostra «📖 N páginas · X% lido» e abre o manual ao tocar. Os livros publicados por docentes abrem o ficheiro anexado.
- **Menu do aluno e do docente:** nova entrada «📖 Biblioteca e manuais». Antes, a Biblioteca só se abria a partir de Materiais.
- **Capas:** passaram para a paleta roxo e verde.

O conteúdo é material didático de demonstração, escrito para a app, e não substitui os manuais adotados pela escola. Respeita a decisão do projeto de não ter um catálogo de livros comerciais: são resumos próprios.

## Ficheiros

- `aplicacao/schoolgether/Services/ManuaisService.cs` — novo: conteúdo dos manuais e progresso.
- `aplicacao/schoolgether/Pages/ManualPages.cs` — novo: índice e leitor.
- `aplicacao/schoolgether/Services/BibliotecaService.cs` — catálogo gerado a partir dos manuais.
- `aplicacao/schoolgether/Models/LivroItem.cs` — linha de leitura e cores das capas.
- `aplicacao/schoolgether/Pages/BibliotecaPage.xaml(.cs)` — tocar no livro para o abrir.
- `aplicacao/schoolgether/Controls/MenuPage.cs` — entrada da Biblioteca.
- `aplicacao/schoolgether/AppShell.xaml.cs` — rotas `Manual` e `ManualLeitor`.

## Verificação

- `dotnet build -f net10.0-android`: sem erros.
- No emulador, com a conta de aluno de demonstração:
  - menu → Biblioteca: os livros novos aparecem com o número de páginas;
  - abrir «Matemática A — Funções» mostra o índice;
  - «Começar a ler» abre a página 1/4;
  - «Seguinte» chega ao fim do capítulo e propõe o desafio;
  - a resposta certa mostra a explicação.
- Não executado: deslizar o dedo, terminar um manual inteiro, os manuais com código (Programação e Bases de Dados), o tema escuro do leitor e a versão Windows.

## Limitações, falhas e trabalho pendente

O conteúdo está no código da app e não na API. O progresso não é partilhado entre dispositivos. Os docentes ainda não podem criar manuais com páginas: só publicam ficheiros.

## Integração e publicação

Enviado para `feature/aplicacao-maui`. Revisão, integração e publicação: não realizado.

## Próximo passo

Rever o conteúdo com os professores de cada disciplina e, mais tarde, guardar os manuais na API para os docentes os poderem editar.
