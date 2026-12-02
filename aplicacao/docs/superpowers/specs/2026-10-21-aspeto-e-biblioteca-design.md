# SchoolGether — Novo aspeto e Biblioteca com livros (design)

Data: 2026-10-21 · Estado: aprovado em conversa. O novo aspeto (secção 4) foi implementado em 2026-10-21; a Biblioteca com livros (secções 5 a 8) está por implementar.

## 1. Objetivo

Tornar a app mais viva e coerente com o logótipo novo (azul-marinho, rosa-claro e cinzento-arroxeado), e dar vida à Biblioteca: o aluno adiciona livros à sua estante e o docente publica livros novos.

Critério de sucesso: ao abrir a app, as páginas usam as cores do logótipo, em modo claro e escuro. Na Biblioteca, um aluno adiciona e remove livros da estante e os livros mantêm-se ao fechar a app. Um docente publica um livro novo e ele aparece no catálogo.

Este documento substitui a decisão anterior de "manter o laranja" (secção 9 de `2026-10-13-perfis-permissoes-design.md`).

## 2. Âmbito

**Dentro do âmbito:**
- Nova paleta, nova letra, estilos centralizados e novo aspeto das páginas.
- Biblioteca com catálogo, estante, pesquisa e publicação de livros.
- Base de dados local SQLite.
- Seletor de perfil de demonstração (aluno ou docente).

**Fora do âmbito (nesta fase):**
- Leitor de livros e proteção de conteúdos das editoras.
- Back-end real e sincronização offline.
- Login real e Shells por perfil (descritos no design de perfis, ainda por implementar).
- Testes automáticos, por não existir projeto de testes na solução.
- Outras funcionalidades que o utilizador referiu como "e etc.", por especificar (secção 10).

## 3. Decisões tomadas

| Decisão | Escolha | Motivo |
|---|---|---|
| Significado de "adicionar livro" | Os dois: aluno adiciona à estante e docente publica | Cobre os dois perfis do design de perfis. |
| Armazenamento | SQLite local | É a base local já prevista no documento do projeto para o modo offline; mais tarde liga-se à API sem refazer. |
| Cores | Derivadas do logótipo, em vez do laranja | Pedido do utilizador. |
| Perfil Docente sem login | Seletor de perfil de demonstração na página de Perfil | Sem ele o botão de publicar nunca apareceria. Sai quando o login existir. |
| Ícones | Emojis nesta fase | Dão cor sem criar ficheiros de ícones; podem ser trocados depois. |
| Letra | Títulos em Merriweather Bold, texto em Open Sans | A serifa robusta combina com as letras "SG" do logótipo; o Open Sans, que o projeto já tem, lê-se bem no telemóvel. |

## 4. Novo aspeto

Paleta:

| Uso | Modo claro | Modo escuro |
|---|---|---|
| Cor principal (botões, separadores, títulos) | `#1B3A63` | `#9DB8E3` |
| Fundo da página | `#F7F2F7` | `#0F1B2D` |
| Cartões | branco | `#1A2A44` |
| Cor suave (realces, ícones) | `#E6D6E3` | `#2B3F63` |
| Destaque vivo (só decoração, nunca texto) | `#E0856B` | `#E0856B` |

O azul-marinho com texto branco tem contraste de cerca de 11:1, acima dos 4,5:1 exigidos pelo documento do projeto. O destaque coral não é usado em texto.

Alterações:
- **Início:** faixa com gradiente (azul-marinho para lilás) atrás do logótipo, saudação com o nome e "Acesso rápido" com 4 cartões coloridos, cada um com ícone em círculo e cor própria.
- **Cartões:** cantos arredondados, sombra suave e mais espaço entre elementos, em todas as páginas.
- **Botões:** azul-marinho com cantos mais arredondados. O botão principal de cada ecrã é largo e fica no fundo.
- **Barra de separadores:** fundo claro, separador ativo em azul-marinho.
- **Ícones:** emojis (📚 📝 ⭐ 🎓) nos cartões, com descrição para leitores de ecrã. Os separadores ficam só com texto, porque os ícones da barra exigem ficheiros de imagem.
- **Páginas ainda vazias** (Testes, Competências, Portefólio): um cartão com ícone, título e uma frase a explicar o que ficará ali.

Os estilos ficam centralizados em `Colors.xaml` e `Styles.xaml`. As chaves de cor existentes mantêm o nome, para as páginas atuais continuarem a funcionar. O logótipo, que tem fundo branco, deve ser tratado no modo escuro (ponto em aberto na secção 10).

Atualização de 2026-10-28 (alinhamento com o site `schoolgether-pap.github.io/SchoolGether`): o azul-marinho mantém-se nas barras e nos títulos, e o laranja do site passa a destacar botões e detalhes.
- Fundo claro creme `#FBF8F3`; cor suave `#F1E2D3`.
- Botões em laranja-queimado `#A85A1C` (tom mais escuro do laranja `#C87532` do site, para o texto branco ter contraste acima de 4,5:1); no modo escuro, `#E0A060`.
- Laranja `#C87532` só em detalhes, como a barra do cartão "Continuar". Cartões de acesso rápido: azul-marinho, castanho `#663A20`, laranja-queimado e azul.
- Gradiente da faixa do Início: azul-marinho para castanho-alaranjado.
- Mensagem "Aprende. Partilha. Cresce." no Início e rodapé "SchoolGether, uma solução SaguiLearn.", como no site.

Atualização de 2026-10-29 (tema igual ao do site, a partir de `css/tokens.css` do `schoolgether-completo.zip`): substitui a mistura anterior. O logótipo azul-marinho da app mantém-se.
- Claro: fundo `#FBF7F2`, cartões brancos, texto `#2D1B12`, castanho da marca `#4A2C1A` (barras, títulos e botões), laranja `#C8651B` em detalhes, cor suave `#F6E3D2`, texto secundário `#6E5849`, linhas `#E6DCCF`.
- Escuro: fundo `#1A110C`, cartões `#241812`, texto `#F6ECE2`, marca `#E8A46A`, texto secundário `#C2AB9A`.
- Faixa do Início com o gradiente da zona de login do site (castanho `#4A2C1A` a escurecer), mensagem "Uma escola ligada. Mais espaço para aprender." e "Aprende. Partilha. Cresce.".
- Letras: o site usa Fraunces e Inter, que só existem em versão variável (o MAUI não seleciona o negrito); mantêm-se Merriweather Bold nos títulos e Open Sans no texto.

Letra:
- Títulos (`Headline`, `SubHeadline` e títulos de secção) em **Merriweather Bold**, serifa robusta que combina com as letras "SG" do logótipo.
- Texto corrido, botões e formulários continuam em **Open Sans**, que o projeto já tem.
- Ficheiro novo: `Resources\Fonts\Merriweather-Bold.ttf` (versão estática, cerca de 276 KB, licença SIL Open Font License), registado em `MauiProgram.cs` com o nome `MerriweatherBold`.
- A licença fica em `docs/licencas/Merriweather-OFL.txt` e não em `Resources\Fonts`, porque tudo o que está nessa pasta é tratado como tipo de letra.
- Usa-se a versão estática do repositório oficial do autor e não a variável do Google Fonts (4,6 MB), porque as fontes variáveis não selecionam o negrito no MAUI.

## 5. Biblioteca

- Barra de pesquisa e duas opções no topo: **Catálogo** e **A minha estante**.
- Lista de cartões de livros, cada um com capa, título, autor, unidade curricular e licença.
- Cada cartão tem o botão **"Adicionar à estante"**, que passa a **"✓ Na estante"**; o livro pode ser removido da estante.
- Sem capa, o cartão mostra um quadrado colorido com as iniciais do título.
- Na primeira abertura, o catálogo é preenchido com 6 livros de exemplo fictícios.

## 6. Publicar livro (só docente)

- Botão **"+ Publicar livro"** na Biblioteca, visível só quando o perfil atual é Docente.
- Formulário com título, autor, unidade curricular, licença (lista: Acesso aberto, Creative Commons, Licença da instituição), capa e ficheiro opcionais.
- Título e unidade curricular são obrigatórios; sem eles o botão **"Publicar"** (largo, no fundo) não avança e mostra a razão.
- Capa e ficheiro são escolhidos no dispositivo e **copiados para a pasta de dados da app**, para continuarem acessíveis offline.
- Ao publicar, o livro entra no catálogo com origem "Docente".

## 7. Dados

Tabelas SQLite (chaves inteiras, como no documento do projeto):

| Tabela | Campos |
|---|---|
| `Livro` | Id, Titulo, Autor, UnidadeCurricular, Licenca, CaminhoCapa (opcional), CaminhoFicheiro (opcional), Origem (Catalogo ou Docente) |
| `Estante` | Id, LivroId (único) |

Componentes:

| Componente | Responsabilidade | Depende de |
|---|---|---|
| `BibliotecaService` | Listar e pesquisar livros, adicionar e remover da estante, publicar, preencher os exemplos | SQLite, `FileSystem.AppDataDirectory` |
| `BibliotecaPage` | Catálogo, estante e pesquisa | `BibliotecaService` |
| `PublicarLivroPage` | Formulário de publicação | `BibliotecaService` |

O serviço é registado na injeção de dependências em `MauiProgram.cs` e as páginas recebem-no no construtor. É acrescentado o pacote NuGet `sqlite-net-pcl` ao projeto.

## 8. Perfil de demonstração

A página de Perfil ganha um seletor "Perfil de demonstração: Aluno ou Docente", marcado como "só demonstração". A escolha é guardada no dispositivo e define o perfil atual (nome, perfil e instituição de demonstração) usado para mostrar ou esconder o botão de publicar. O seletor é removido quando o login e os Shells por perfil existirem.

## 9. Verificação

- Compilar para Windows e Android sem erros nem avisos.
- Verificação manual: adicionar um livro à estante, fechar e reabrir a app e confirmar que se mantém; remover da estante; mudar para Docente, publicar um livro e vê-lo no catálogo; alternar entre modo claro e escuro e confirmar que os textos continuam legíveis.
- Confirmar que os títulos aparecem em Merriweather e o resto em Open Sans, em Windows e em Android.

## 10. Pontos em aberto

- Confirmar com o utilizador o que mais está incluído em "e etc." (por exemplo, adicionar testes ou competências).
- Tratar o logótipo com fundo branco no modo escuro (tornar o fundo transparente ou usar uma variante).
- Substituir os emojis por ícones próprios, se se quiser um aspeto mais uniforme.
- Leitor e proteção dos conteúdos, que ficam para uma fase posterior.

## 11. Estrutura alinhada com o site (2026-10-29)

A partir do `schoolgether-completo.zip` (site), a app passa a seguir a estrutura do site por função. Isto substitui os separadores Início, Biblioteca, Testes, Competências e Portefólio, e o seletor de perfil de demonstração.

- **Login** (`LoginPage`): igual ao do site, com as mesmas contas de teste e a mesma validação (SHA-256 de `schoolgether:v1:<e-mail>:<senha>`, só os hashes ficam no código). A conta é criada pela instituição, por isso não há registo.
- **Sessão** (`SessionService`): guarda função, nome e e-mail, nunca a senha.
- **Aluno** (feito): separadores Hoje (aulas do dia, avisos, trabalhos com prazo), Notas (média global e por disciplina), Materiais (filtro por disciplina), Biblioteca (livros, estante) e Progresso (percurso e objetivos). O Perfil abre pelo ícone da barra e tem "Terminar sessão".
- **Instituição, professor e administração**: entram no login e mostram "em desenvolvimento" (`EmBrevePage`). A publicação de livros (Biblioteca) fica para a área do professor.
- **Dados**: os da escola de demonstração do site (`data/escola.js`), só para o "Aluno de teste", em `EscolaDemo`.
- **Navegação**: o login e o ecrã "em desenvolvimento" ficam dentro do Shell. No Android, uma página fora do Shell como raiz da janela faz a app fechar (`NavigationRootManager_ElementBasedFragment`).
- **Android**: `Platforms/Android/Resources/values/styles.xml` indica o estilo Material da barra de separadores, porque o do tema do MAUI faz a app fechar com o Material 1.12.
