# Cadastro de Fundações de Apoio

Este projeto foi desenvolvido para cumprir o desafio do processo seletivo de estágio proposto pela Cientec. Pelo formulário, é possível cadastrar uma fundação e buscar os dados pelo CNPJ. Na tela de consulta também é possível editar ou excluir o cadastro.

Usei C# com o `HttpListener` do .NET para receber os pedidos do navegador, sem framework web. A interface foi feita com HTML e CSS, e os dados ficam salvos em um arquivo SQLite criado na primeira execução.

## Como rodar

1. Instale o [SDK do .NET 10](https://dotnet.microsoft.com/pt-br/download/dotnet/10.0). Para conferir a instalação, abra um terminal e rode `dotnet --list-sdks`. Deve aparecer uma versão que comece com `10.0`.
2. Extraia o ZIP e abra o terminal na pasta deste README.
3. Rode o comando abaixo. Na primeira vez, ele baixa as dependências do projeto.

```sh
dotnet run --project CadastroFundacoes
```

Abra http://localhost:8080/ no navegador e deixe o terminal aberto enquanto usa o sistema. Para encerrar, pressione **Ctrl+C**.

Para experimentar, cadastre uma fundação com o CNPJ `12.345.678/0001-95`, por exemplo, ou qualquer outro CNPJ válido e depois pesquise, por exemplo, por `12345678000195` ou pelo CNPJ informado. A consulta funciona com ou sem pontuação. Se tentar cadastrar o mesmo CNPJ outra vez, o sistema avisa que ele já existe no sistema.

## Como rodar os testes

Na mesma pasta, execute:

```sh
dotnet run --project CadastroFundacoes.Testes
```

São sete testes: quatro verificam a validação do CNPJ e três verificam o bloqueio de cadastros duplicados, a alteração e a exclusão. Esses três usam bancos temporários, separados dos cadastros feitos pelo navegador.