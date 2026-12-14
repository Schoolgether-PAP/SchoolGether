# Aplicação das referências profissionais aos painéis

Objetivo: aplicar os quatro PNG fornecidos aos espaços de professor, aluno, administrador institucional e global, adaptando os conteúdos às funções existentes.

Arquitetura: folha global exclusiva dos painéis, com componentes Razor de tarefas reorganizados. Manter .NET 10, contratos, isolamento institucional, paginação, confirmações e pedidos pendentes. Não publicar nem alterar dados reais.

- [x] Inspecionar quatro imagens e identificar superfícies, cores, navegação e composição.
- [x] Aplicar tokens e cabeçalho/navegação partilhados em professional-panels.css e incluir no index da aplicação.
- [x] Reorganizar lista e detalhe em CourseworkWorkspace.razor e folha isolada, preservando handlers e avaliação anterior.
- [x] Compilar, executar os 77 testes Web e revisão independente; retirar ordenação parcial de páginas identificada pelo revisor.
- [x] Verificar visualmente temas e breakpoints, professor/aluno/administração e menus.
- [x] Registar evidências e disponibilizar demonstração local.

Referência visual autoritativa: ZIP fornecido pelo utilizador, extraído apenas em artifacts/panel-design-20261210. Não inserir os exemplos fictícios nas contas reais nem criar controlos sem função para imitar o PNG.
