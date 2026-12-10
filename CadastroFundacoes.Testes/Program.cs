int total = 0;
int falhas = 0;

TestarValidacaoDeCnpj();
TestarCnpjDuplicado();
TestarAlteracaoDeTelefone();
TestarExclusaoDeFundacao();

Console.WriteLine($"RESULTADO: {total - falhas} de {total} testes passaram.");
return falhas == 0 ? 0 : 1;

void TestarValidacaoDeCnpj() {
    var casos = new[] {
        (Descricao: "Aceita CNPJ válido com pontuação", Cnpj: "12.345.678/0001-95", DeveAceitar: true),
        (Descricao: "Aceita o mesmo CNPJ sem pontuação", Cnpj: "12345678000195", DeveAceitar: true),
        (Descricao: "Recusa dígito verificador incorreto", Cnpj: "12.345.678/0001-96", DeveAceitar: false),
        (Descricao: "Recusa CNPJ com apenas três dígitos", Cnpj: "123", DeveAceitar: false)
    };

    foreach (var caso in casos) {
        var fundacao = CriarFundacao("Fundação de Teste", caso.Cnpj);
        string? erro = fundacao.Validar();
        bool aceitou = erro is null;

        RegistrarResultado(caso.Descricao, aceitou == caso.DeveAceitar);
        if (aceitou != caso.DeveAceitar)
            Console.WriteLine($"Resultado da validação: {erro ?? "cadastro aceito"}");
    }
}

void TestarCnpjDuplicado() {
    var pasta = Directory.CreateTempSubdirectory("teste-fundacoes-");

    try {
        var banco = new BancoDeDados(Path.Combine(pasta.FullName, "teste.db"));
        banco.Inicializar();

        var primeira = CriarFundacao("Fundação A", "12.345.678/0001-95");
        var segunda = CriarFundacao("Fundação B", "12345678000195");

        bool cadastrouPrimeira = banco.Cadastrar(primeira);
        bool cadastrouSegunda = banco.Cadastrar(segunda);
        var encontrada = banco.BuscarCnpj(primeira.Cnpj);

        RegistrarResultado(
            "Recusa o CNPJ duplicado e preserva a Fundação A",
            cadastrouPrimeira && !cadastrouSegunda && encontrada?.Nome == primeira.Nome);
    }
    finally {
        pasta.Delete(recursive: true);
    }
}

void TestarAlteracaoDeTelefone() {
    var pasta = Directory.CreateTempSubdirectory("teste-alteracao-");

    try {
        var banco = new BancoDeDados(Path.Combine(pasta.FullName, "teste.db"));
        banco.Inicializar();

        var original = CriarFundacao("Fundação A", "12.345.678/0001-95");
        bool cadastrou = banco.Cadastrar(original);

        var edicao = new Fundacao {
            Nome = original.Nome,
            Cnpj = original.Cnpj,
            Email = original.Email,
            Telefone = "(31) 98888-4321",
            Instituicao = original.Instituicao
        };

        bool alterou = banco.Alterar(original.Cnpj, edicao) == ResultadoAlteracao.Alterada;
        var encontrada = banco.BuscarCnpj(original.Cnpj);

        bool dadosCorretos = encontrada is not null
            && encontrada.Telefone == edicao.Telefone
            && encontrada.Nome == original.Nome
            && encontrada.Cnpj == original.Cnpj
            && encontrada.Email == original.Email
            && encontrada.Instituicao == original.Instituicao;

        RegistrarResultado(
            "Altera o telefone e preserva os outros dados da fundação",
            cadastrou && alterou && dadosCorretos);
    }
    finally {
        pasta.Delete(recursive: true);
    }
}

void TestarExclusaoDeFundacao() {
    var pasta = Directory.CreateTempSubdirectory("teste-exclusao-");

    try {
        var banco = new BancoDeDados(Path.Combine(pasta.FullName, "teste.db"));
        banco.Inicializar();

        var fundacaoA = CriarFundacao("Fundação A", "12.345.678/0001-95");
        var fundacaoB = CriarFundacao("Fundação B", "11.222.333/0001-81");

        bool cadastrouA = banco.Cadastrar(fundacaoA);
        bool cadastrouB = banco.Cadastrar(fundacaoB);

        bool excluiuA = banco.Excluir(fundacaoA.Cnpj);

        var consultaA = banco.BuscarCnpj(fundacaoA.Cnpj);
        var consultaB = banco.BuscarCnpj(fundacaoB.Cnpj);

        bool passou = cadastrouA && cadastrouB && excluiuA
            && consultaA is null
            && consultaB?.Nome == fundacaoB.Nome;

        RegistrarResultado(
            "Exclui a Fundação A e mantém a Fundação B cadastrada",
            passou);
    }
    finally {
        pasta.Delete(recursive: true);
    }
}

static Fundacao CriarFundacao(string nome, string cnpj) {
    return new Fundacao {
        Nome = nome,
        Cnpj = Fundacao.PadronizarCnpj(cnpj),
        Email = "contato@example.org",
        Telefone = "(31) 99999-1234",
        Instituicao = "Universidade de Teste"
    };
}

void RegistrarResultado(string descricao, bool passou) {
    total++;
    if (!passou)
        falhas++;

    Console.WriteLine($"{(passou ? "PASSOU" : "FALHOU")}: {descricao}");
}
