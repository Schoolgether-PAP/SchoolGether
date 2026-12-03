# 2026-12-03 — Melhorias na área do aluno

- Autor humano / ferramenta de IA: equipa SchoolGether / Claude Code
- Ramo e commit de base: `feature/aplicacao-maui`
- Pedido / objetivo: ver o que falta na parte dos alunos e fazer o que falta.
- Estado: concluído
- PR, se existir: o mesmo do ramo `feature/aplicacao-maui`

## Alterações e razão

A revisão encontrou 10 falhas na área do aluno. As 10 foram resolvidas.

1. **Entregar trabalhos feitos fora da app** (rota nova `EntregarTrabalho`). Antes, o aluno só podia marcar o trabalho como entregue. Agora pode:
   - escrever um texto;
   - juntar uma foto (📷) ou um ficheiro (📎).

   Depois de entregar, o aluno vê a entrega e pode alterá-la, anulá-la ou fazer uma pergunta ao professor. Se a entrega for depois do prazo, a app diz que foi «fora do prazo».
2. **Rascunho automático.** Um trabalho feito na app guarda cada resposta. O botão passa a «Continuar (x/y respondidas)» e as respostas voltam a aparecer marcadas. O rascunho é apagado quando o trabalho é enviado.
3. **Dúvidas ao professor** (`Duvidas`):
   - o aluno escolhe a disciplina e, se quiser, o trabalho;
   - o docente tem «Dúvidas dos alunos» (`DuvidasDocente`) no menu e no resumo, com o número por responder;
   - a resposta aparece ao aluno com «Respondida», e o menu mostra o número de respostas novas.
4. **Comentário do professor.**
   - O docente pode comentar cada entrega e abrir o ficheiro do aluno, na lista de entregas e na ficha do aluno.
   - O aluno vê o comentário nos Trabalhos e na correção.
5. **Página de avisos** (`AvisosAluno`):
   - mostra todos os avisos e marca os novos;
   - a página inicial mostra só os 3 mais recentes e tem o botão «Ver todos os avisos».
6. **Objetivos editáveis.** Em «O meu progresso» o aluno pode:
   - criar objetivos;
   - mudar o progresso (+10 %, −10 %, concluído);
   - mudar o nome;
   - apagar.
7. **Prazos no calendário.** Os prazos dos trabalhos aparecem como 📝, junto dos eventos, com a hora de entrega e o estado. Tocar num prazo abre o trabalho. Isto vale para o aluno e para o docente.
8. **Lembretes de prazos (Android).**
   - A app agenda uma notificação 24 h antes de cada prazo, ou 2 h antes se já faltar menos de um dia.
   - Pede autorização uma vez.
   - Pode ser desligada no menu.
   - Os lembretes são cancelados ao sair da conta.
9. **Resumo na página inicial.** O resumo deslizante do aluno tem cartões novos:
   - «Atenção ao prazo», quando há um trabalho urgente;
   - «As minhas notas»;
   - avisos novos;
   - dúvidas.
10. **Dados por conta.** As notas, as entregas, os rascunhos, os objetivos e os avisos vistos de uma conta real ficam separados por conta, com uma chave derivada do email (SHA-256). Uma conta real já não vê as notas de exemplo. A média, o progresso, «Onde posso melhorar» e as conquistas usam todos as mesmas notas: as de exemplo, as dos trabalhos feitos na app e as dadas pelo professor.

## Ficheiros

- `aplicacao/schoolgether/Services/AlunoService.cs` — novo: notas, entregas com ficheiro, rascunhos, objetivos, avisos vistos e dúvidas.
- `aplicacao/schoolgether/Services/LembretesService.cs` e `Platforms/Android/LembreteReceiver.cs` — novos: lembretes de prazos.
- `aplicacao/schoolgether/Pages/AlunoPages.cs` — novo: entregar trabalho, avisos, dúvidas (aluno e docente).
- `aplicacao/schoolgether/Pages/TurmasPage.xaml(.cs)`, `TrabalhosPage.xaml.cs`, `FazerTrabalhoPage.xaml.cs`, `CorrecaoPage.xaml.cs`, `ProgressoPage.cs`, `CalendarioPage.xaml.cs`, `ProfTrabalhoPage.cs`, `DocentePages.cs`, `PerfilPage.xaml.cs`, `TurmaDetalhePage.xaml.cs`, `MelhorarPage.cs`, `ConquistasPage.cs` — ligações às funções novas.
- `aplicacao/schoolgether/Services/TarefasService.cs`, `EscolaService.cs`, `ProfessorService.cs`, `ConquistasService.cs`, `SessionService.cs` — chaves por conta, comentários do professor, cancelar lembretes.
- `aplicacao/schoolgether/Controls/MenuPage.cs`, `AppShell.xaml.cs`, `Platforms/Android/AndroidManifest.xml` — menu, rotas e autorização `POST_NOTIFICATIONS`.

## Verificação

- `dotnet build -f net10.0-android`: sem erros.
- No emulador, com as contas de demonstração:
  - página inicial com «Atenção ao prazo»;
  - pedido de autorização das notificações (recusado no teste);
  - alarme registado (`dumpsys alarm`);
  - prazos 📝 no calendário;
  - rascunho: «Continuar (1/4 respondidas)», e a resposta volta a aparecer;
  - entrega com texto (mostrada como «fora do prazo»);
  - dúvida enviada, respondida na área do docente e mostrada ao aluno com «Respondida» (o menu mostrou 1 resposta nova).
- Não executado:
  - a notificação real (a autorização foi recusada);
  - anexar foto ou ficheiro;
  - comentário do professor numa entrega;
  - objetivos editáveis;
  - página de avisos;
  - contas reais da API;
  - tema escuro;
  - versão Windows.

## Limitações, falhas e trabalho pendente

Tudo fica guardado no dispositivo (Preferences e a pasta da app), como o resto da demonstração. As dúvidas e os comentários só passam entre aluno e docente no mesmo telemóvel. Para os partilhar a sério, a API precisa de endpoints para entregas, dúvidas e comentários. Os lembretes existem só no Android. No Windows, a opção não faz nada.

## Integração e publicação

Enviado para `feature/aplicacao-maui`. Revisão, integração e publicação: não realizado.

## Próximo passo

Testar o que ficou por verificar. Quando a API tiver os endpoints, guardar lá as entregas, as dúvidas e os comentários.
