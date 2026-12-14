# Calendário escolar

A área web usa uma grelha mensal de 42 dias ou uma semana de sete dias, sempre de segunda-feira a domingo. Inclui os dias vizinhos visíveis, Hoje, agenda do dia selecionado, detalhe por seleção e formulário dedicado. As horas e o dia de hoje seguem Europe/Lisbon. Um evento aparece em cada dia com que se sobrepõe; o instante de fim é exclusivo. O formulário recusa horas inexistentes ou repetidas na mudança de hora e duração não positiva ou superior a 31 dias.

## Permissões

O administrador da instituição publica eventos e pode editar, aprovar, rejeitar ou cancelar nos estados autorizados. O professor propõe eventos e só pode editar ou cancelar as próprias propostas pendentes. O aluno consulta apenas eventos publicados. As leituras mantêm a instituição da sessão; não existem novas permissões de funcionários nem integração com calendários externos.

`GET /api/v1/calendar/events/{id}` permite consultar a versão atual para detalhe e reconciliação, com as mesmas permissões de leitura da listagem. Um aluno recebe 404 para estados não publicados; outra instituição recebe 404 e o administrador global não tem acesso ao módulo.

## Carregamento e recuperação

`CalendarApiClient.ListRangeAsync` percorre todas as páginas do intervalo. Só entrega o resultado depois de verificar a totalidade, os números e tamanhos das páginas, total estável e identificadores sem duplicação. Falha, cancelamento ou mudança de sessão não entregam páginas parciais. O ecrã conserva a grelha, dia e formulário anteriores quando a mudança de período falha. Sem intervalo confirmado, não apresenta uma agenda vazia como se o carregamento tivesse sido concluído.

A API usa paginação por deslocamento, sem uma fotografia transacional de todas as páginas. Mudanças simultâneas detetáveis (total ou identificadores repetidos) obrigam a atualizar; não existe garantia de fotografia atómica entre pedidos distintos.

Antes de mudar dia, período, vista, filtro, evento, formulário ou área do painel, alterações por guardar pedem confirmação. O painel institucional e o painel de professor/aluno chamam `ConfirmLeaveAsync`. O `AccountChangeGuard` impede mudança de conta enquanto existe envio ou resultado incerto; a navegação de rota usa `NavigationLock`, incluindo o aviso nativo para saída externa.

Uma criação sem resposta conserva o pedido original e a chave, congela o formulário e permite apenas repetir esse pedido. Uma alteração sem resposta conserva também o pedido e consulta primeiro a versão atual: confirma o resultado coincidente, repete apenas com a versão original ainda presente, ou mantém os campos num conflito para revisão explícita. Aprovar, rejeitar e cancelar têm confirmação e o mesmo princípio de consulta antes de repetir após resposta perdida. As operações em curso são canceladas ao mudar de sessão; respostas antigas não podem repor o detalhe da conta anterior.

## Verificação local (12/12/2026)

- Web: 29 testes focados de calendário e proteção de editores existentes passaram, incluindo grelha, vários dias, mudança de hora, conservação do período em erro, descarte recusado, navegação institucional, criação incerta, reconciliação de alteração/estado e resposta tardia após troca de conta.
- ApiClient: nove testes de calendário passaram, incluindo paginação completa, falha numa página posterior e total alterado.
- API HTTP: sete testes de calendário passaram, incluindo detalhe isolado por instituição/publicação, paginação com 31 eventos e limites de sobreposição exclusivos.

Sem novas dependências, migrações, recorrência ou publicação online nesta alteração. As verificações gerais e a demonstração visual da entrega são registadas pelo coordenador em conjunto com planificações e materiais.
