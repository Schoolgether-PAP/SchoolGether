# 2026-12-13 — Pesquisa comum e conversas por scroll

- Ferramenta: Codex; ramo feature/learning-material-files, preservando alterações anteriores.
- Pedido: barra única, sugestões/destaque/teclado, filtros em menus e etiquetas, vazio útil em todas as listagens pertinentes; remover paginação de conversas.
- Estado: implementado e verificado automaticamente no âmbito de pesquisa; inspeção visual pendente.
- PR: não criado.

## Alterações e ficheiros

`Layout/WorkspaceSearch*`, `WorkspaceFilter*`, `WorkspaceSearchEmpty*`, `SearchHighlight*`, `SearchMessages*`, `wwwroot/workspace-search.js`: componentes comuns e recursos portugueses. `CourseworkWorkspace.Search.cs` e Razor/recursos/CSS integram filtros, sugestões, metadados e estados. `Conversations/ChatWorkspace.Search.cs`, `.Scroll.cs`, Razor/CSS e `wwwroot/chat.js`: pesquisa comum, scroll incremental, invalidação e erros recuperáveis. Listagens em Academic, Learning, Calendar, Support e Platform passam ao padrão partilhado.

Backend Academic/Learning/Coursework e quatro clientes/contratos: contexto autorizado em todos os anos, pesquisa em SQL, metadados e prazo Lisboa; batch de IDs elegíveis evita N+1. Sem mudança de esquema/dependências. Documentação detalhada em docs/unified-search.md e plano em docs/superpowers/plans/2026-12-13-unified-search.md.

## Verificação e revisão

Web167/167; HTTP Unified1/1+regressões7/7; ApiClient1/1 (quatro clientes); Node2/2. Oracle MySQL8 opt-in temporário UnifiedSearch1/1 e Activity1/1 aprovados sem skips e isolados. Release API/Web e smoke HTTP na demonstração aprovados. Revisões independentes reportaram N+1, três filas de pesquisa e dois problemas no scroll; corrigidos, cobertos por testes e revistos novamente sem novos achados acionáveis. Falso pressuposto de dois selects do calendário corrigido no teste para verificar o filtro real.

Tentativas falhadas: suite Web intermédia151pass/6fail (módulo JS opcional null e duas expectativas antigas do calendário), corrigidas antes dos167pass; regressões red/green documentadas nos logs locais. Restore do helper exigiu escalada para ler configuração NuGet local; aprovado, fontes remotas desativadas. Testes MySQL inicialmente concorrentes colidiram na mesma fixture durante Seed; repetidos isoladamente, sem alterar produto para ocultar a falha. Logs/helper em C:/PAP/artifacts/unified-search-20261213, fora do Git.

## Limitações e publicação

Sem observação visual desktop/móvel/temas: CUA bloqueou anteriormente e não houve contorno. Componentes/testes não provam fidelidade pixel a pixel. Autosave, agendamento, rich text e rubricas da imagem do editor continuam pendentes; gravação explícita/publicação/escala/anexos existentes preservados, limite10MB.

Sem commit, push, integração ou publicação online. Nova fixture de demonstração em63476/API63474, anterior63472 preservada. Nenhuma base de produção utilizada.

## Próximo passo

Codex: inspeção visual quando o acesso estiver disponível; depois desenvolver as opções adicionais do editor ilustrado, com regras persistentes e sem controlos simulados.
