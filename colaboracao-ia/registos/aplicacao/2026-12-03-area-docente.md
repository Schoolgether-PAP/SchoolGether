# 2026-12-03 — Melhorias na área do docente

- Autor humano / ferramenta de IA: equipa SchoolGether / Claude Code
- Ramo e commit de base: `feature/aplicacao-maui`
- Pedido / objetivo: rever a parte do docente, ver onde é preciso melhorar e fazer o que falta.
- Estado: concluído
- PR, se existir: o mesmo do ramo `feature/aplicacao-maui`

## Alterações e razão

A revisão encontrou 10 falhas na área do docente. As 10 foram resolvidas.

1. **Página inicial do docente.** Antes só tinha a lista de turmas. Agora tem um resumo deslizante com 6 cartões:
   - entregas por corrigir;
   - próximo prazo;
   - alunos em risco;
   - próximo evento e propostas à espera;
   - avisos;
   - manuais.

   O botão «Trabalhos e notas» passou para cima das turmas.
2. **Turma por dentro** (rota nova `TurmaDocente`). Abre-se com «Ver detalhes da turma» e mostra:
   - média da turma, % de entregas, por corrigir e alunos em risco;
   - atalhos para Pauta, novo trabalho, Materiais e aviso para a turma;
   - alunos que precisam de atenção (média negativa ou 2 ou mais trabalhos em falta);
   - os 3 temas mais difíceis;
   - os trabalhos e a lista de todos os alunos.
3. **Ficha do aluno** (`AlunoDocente`). Mostra:
   - média, entregas e trabalhos em falta;
   - email, com botão «Copiar»;
   - um conselho automático;
   - cada trabalho com a nota ou o estado. Tocar num trabalho entregue fora da app permite dar a nota.

   Abre-se a partir da turma, da pauta e da lista de entregas de um trabalho.
4. **Nome do docente.** Numa conta real da API, a app mostra o nome da pessoa em vez de «Docente de Exemplo». A constante `NomeDocente` continua a ser só a chave dos dados de demonstração.
5. **Pauta** (`Pauta`). Grelha alunos × trabalhos com cores e a média final. «F» marca um trabalho em falta. Tocar no nome abre a ficha. «Exportar pauta (CSV)» cria um ficheiro com separador `;` e UTF-8 com BOM, para o Excel, e partilha-o.
6. **Trabalhos.**
   - Os trabalhos criados na app podem ser editados: título, descrição, data e perguntas.
   - Um trabalho novo pode ser publicado em várias turmas de uma vez.
   - Na turma, «+ Trabalho» já traz essa turma escolhida.
7. **Avisos por turma.** O aviso pode ser para todas as turmas ou só para uma. O aluno só vê os gerais e os da sua turma. A lista mostra para quem é o aviso e quem o escreveu.
8. **Calendário com propostas.** O docente usa «Propor evento à direção», e a proposta fica «à espera». A instituição tem «Eventos propostos» no menu, com o número de pendentes:
   - pode aprovar ou recusar, com motivo opcional;
   - vê um aviso se a hora coincide com outro evento.

   Os eventos aprovados aparecem no calendário de todos. Isto segue o fluxo descrito no `CONTEXTO.md`.
9. **Resumo do Perfil do docente.** Tocar no resumo abre «O meu resumo»: números gerais e um cartão por turma.
10. **Manuais escritos pelo docente** (`MeusManuais`, `EditarManual`):
    - capítulos com emoji e título;
    - páginas com explicação, «a reter» (um ponto por linha) e exemplo, que pode ser código;
    - desafio opcional por capítulo, com a resposta certa e duas erradas. A posição da certa varia.

    O manual entra no catálogo da Biblioteca e abre no leitor de manuais que já existia. Pode ser editado ou apagado; ao apagar, sai também do catálogo.

Também foi corrigido um erro antigo: o «Aluno de Exemplo» era contado duas vezes na turma A, porque já estava na lista de alunos da escola.

## Ficheiros

- `aplicacao/schoolgether/Pages/DocentePages.cs` — novo: turma, ficha do aluno, pauta e resumo do docente.
- `aplicacao/schoolgether/Pages/EventosManuaisPages.cs` — novo: propor evento, aprovar eventos, os meus manuais e editor de manuais.
- `aplicacao/schoolgether/Services/ProfessorService.cs` — resumo dos alunos, ficha, propostas de eventos, editar trabalho, avisos com turma.
- `aplicacao/schoolgether/Services/EscolaService.cs` — `NomeDocenteAtual`/`Mostrar`, `Aviso` com turma e autor, `AvisosDoAluno`, eventos aprovados.
- `aplicacao/schoolgether/Services/ManuaisService.cs` — manuais dos docentes (guardados no dispositivo).
- `aplicacao/schoolgether/Services/BibliotecaService.cs` — sincroniza o catálogo com os manuais dos docentes.
- `aplicacao/schoolgether/Pages/TurmasPage.xaml(.cs)`, `AvisosPage.cs`, `CriarTrabalhoPage.cs`, `ProfTrabalhoPage.cs`, `CalendarioPage.xaml.cs`, `PerfilPage.xaml.cs`, `TurmaDetalhePage.xaml.cs`, `MaterialDetalhePage.xaml.cs`, `ManualPages.cs` — ligações às páginas novas e ajustes.
- `aplicacao/schoolgether/Services/OfflineService.cs`, `Controls/MenuPage.cs`, `AppShell.xaml.cs` — nome do docente, menu e rotas.

## Verificação

- `dotnet build -f net10.0-android`: sem erros.
- No emulador, com as contas de demonstração:
  - docente:
    - página inicial com o resumo novo;
    - turma A com números, alunos em risco, trabalhos e alunos;
    - pauta;
    - ficha da Beatriz Lopes;
    - nota 14 dada na ficha, e a média e o risco atualizaram-se;
    - proposta de evento enviada (aparece «1 à espera»);
    - manual novo criado, que aparece na lista e abre no leitor;
  - instituição: «Eventos propostos» com 1 pendente, aprovado;
  - aluno: o evento aprovado aparece no calendário a 10/12.
- Não executado:
  - aviso só para uma turma;
  - editar um trabalho;
  - publicar em várias turmas;
  - exportar o CSV;
  - recusar uma proposta;
  - editar ou apagar um manual;
  - tema escuro das páginas novas;
  - versão Windows.

## Limitações, falhas e trabalho pendente

Tudo isto fica guardado no dispositivo (Preferences), como o resto da demonstração: propostas, manuais, avisos por turma e notas. A API ainda não tem estes dados, por isso não são partilhados entre telemóveis. As entregas dos outros alunos continuam simuladas. Os dados de teste usados no emulador (o manual «Vetores sem medo» e o evento «Feira de ciencia») ficaram só nesse emulador.

## Integração e publicação

Enviado para `feature/aplicacao-maui`. Revisão, integração e publicação: não realizado.

## Próximo passo

Testar o que ficou por verificar e, quando a API tiver os endpoints, guardar lá as propostas, os avisos e os manuais.
