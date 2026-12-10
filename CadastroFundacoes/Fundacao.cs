using System.Net.Mail;

public class Fundacao {
    public required string Nome { get; init; }
    public required string Cnpj { get; init; }
    public required string Email { get; init; }
    public required string Telefone { get; init; }
    public required string Instituicao { get; init; }

    public static string PadronizarCnpj(string? valor) {
        return (valor ?? "")
            .Trim()
            .ToUpperInvariant()
            .Replace(".", "")
            .Replace("/", "")
            .Replace("-", "");
    }

    public string? Validar() {
        if (string.IsNullOrWhiteSpace(Nome)) {
            return "Informe o nome da fundação.";
        }

        if (!CnpjValido(Cnpj)) {
            return "Informe um CNPJ válido. Confira os caracteres e os dígitos verificadores.";
        }

        if (!MailAddress.TryCreate(Email, out var endereco) || endereco.Address != Email) {
            return "Informe um e-mail válido, como contato@fundacao.org.br.";
        }

        if (!TelefoneValido(Telefone)) {
            return "Informe um telefone com DDD, usando de 10 a 15 dígitos.";
        }

        if (string.IsNullOrWhiteSpace(Instituicao)) {
            return "Informe o nome da instituição apoiada.";
        }

        return null;
    }

    private static bool CnpjValido(string cnpj) {
        if (cnpj.Length != 14) {
            return false;
        }

        string baseCnpj = cnpj[..12];
        string digitosInformados = cnpj[12..];

        if (!baseCnpj.All(char.IsAsciiLetterOrDigit)) {
            return false;
        }

        if (!digitosInformados.All(char.IsAsciiDigit)) {
            return false;
        }

        if (cnpj.All(caractere => caractere == cnpj[0])) {
            return false;
        }

        int primeiroDigito = CalcularDigitoVerificador(baseCnpj);
        int segundoDigito = CalcularDigitoVerificador(baseCnpj + primeiroDigito);

        return digitosInformados == $"{primeiroDigito}{segundoDigito}";
    }

    private static int CalcularDigitoVerificador(string baseCnpj) {
        int soma = 0;
        int peso = 2;

        for (int i = baseCnpj.Length - 1; i >= 0; i--) {
            int valor = baseCnpj[i] - '0';
            soma += valor * peso;
            peso = peso == 9 ? 2 : peso + 1;
        }

        int resto = soma % 11;
        return resto < 2 ? 0 : 11 - resto;
    }

    private static bool TelefoneValido(string telefone) {
        string numero = telefone.StartsWith('+') ? telefone[1..] : telefone;
        int quantidadeDigitos = 0;

        foreach (char caractere in numero) {
            if (char.IsAsciiDigit(caractere)) {
                quantidadeDigitos++;
            } else if (caractere != ' ' && caractere != '(' && caractere != ')' && caractere != '-') {
                return false;
            }
        }

        return quantidadeDigitos is >= 10 and <= 15;
    }
}