using Microsoft.Data.Sqlite;

public enum ResultadoAlteracao {
    Alterada,
    NaoEncontrada,
    CnpjDuplicado
}

public class BancoDeDados {
    private const int CodigoViolacaoUnique = 2067;
    private readonly string stringDeConexao;

    public BancoDeDados(string caminhoBanco = "fundacoes.db") {
        stringDeConexao = new SqliteConnectionStringBuilder {
            DataSource = caminhoBanco,
            Pooling = false
        }.ToString();
    }

    public void Inicializar() {
        using var conexao = new SqliteConnection(stringDeConexao);
        conexao.Open();

        using var comando = conexao.CreateCommand();
        comando.CommandText = """
            CREATE TABLE IF NOT EXISTS Fundacoes (
                Id INTEGER PRIMARY KEY,
                Nome TEXT NOT NULL,
                Cnpj TEXT NOT NULL UNIQUE,
                Email TEXT NOT NULL,
                Telefone TEXT NOT NULL,
                Instituicao TEXT NOT NULL
            );
            """;

        comando.ExecuteNonQuery();
    }

    public bool Cadastrar(Fundacao fundacao) {
        using var conexao = new SqliteConnection(stringDeConexao);
        conexao.Open();

        using var comando = conexao.CreateCommand();
        comando.CommandText = """
            INSERT INTO Fundacoes (Nome, Cnpj, Email, Telefone, Instituicao)
            VALUES ($nome, $cnpj, $email, $telefone, $instituicao)
            ON CONFLICT(Cnpj) DO NOTHING;
            """;

        AdicionarParametrosFundacao(comando, fundacao);
        return comando.ExecuteNonQuery() == 1;
    }

    public Fundacao? BuscarCnpj(string cnpj) {
        using var conexao = new SqliteConnection(stringDeConexao);
        conexao.Open();

        using var comando = conexao.CreateCommand();
        comando.CommandText = """
            SELECT Nome, Cnpj, Email, Telefone, Instituicao
            FROM Fundacoes
            WHERE Cnpj = $cnpj;
            """;

        comando.Parameters.AddWithValue("$cnpj", cnpj);

        using var leitor = comando.ExecuteReader();

        if (!leitor.Read()) {
            return null;
        }

        return new Fundacao {
            Nome = (string)leitor["Nome"],
            Cnpj = (string)leitor["Cnpj"],
            Email = (string)leitor["Email"],
            Telefone = (string)leitor["Telefone"],
            Instituicao = (string)leitor["Instituicao"]
        };
    }

    public ResultadoAlteracao Alterar(string cnpjOriginal, Fundacao fundacao) {
        using var conexao = new SqliteConnection(stringDeConexao);
        conexao.Open();

        using var comando = conexao.CreateCommand();
        comando.CommandText = """
            UPDATE Fundacoes
            SET Nome = $nome,
                Cnpj = $cnpj,
                Email = $email,
                Telefone = $telefone,
                Instituicao = $instituicao
            WHERE Cnpj = $cnpjOriginal;
            """;

        AdicionarParametrosFundacao(comando, fundacao);
        comando.Parameters.AddWithValue("$cnpjOriginal", cnpjOriginal);

        try {
            int linhasAlteradas = comando.ExecuteNonQuery();

            return linhasAlteradas == 1
                ? ResultadoAlteracao.Alterada
                : ResultadoAlteracao.NaoEncontrada;
        } catch (SqliteException erro) when (erro.SqliteExtendedErrorCode == CodigoViolacaoUnique) {
            return ResultadoAlteracao.CnpjDuplicado;
        }
    }

    public bool Excluir(string cnpj) {
        using var conexao = new SqliteConnection(stringDeConexao);
        conexao.Open();

        using var comando = conexao.CreateCommand();
        comando.CommandText = "DELETE FROM Fundacoes WHERE Cnpj = $cnpj;";
        comando.Parameters.AddWithValue("$cnpj", cnpj);

        return comando.ExecuteNonQuery() == 1;
    }

    private static void AdicionarParametrosFundacao(SqliteCommand comando, Fundacao fundacao) {
        comando.Parameters.AddWithValue("$nome", fundacao.Nome);
        comando.Parameters.AddWithValue("$cnpj", fundacao.Cnpj);
        comando.Parameters.AddWithValue("$email", fundacao.Email);
        comando.Parameters.AddWithValue("$telefone", fundacao.Telefone);
        comando.Parameters.AddWithValue("$instituicao", fundacao.Instituicao);
    }
}