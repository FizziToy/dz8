using System;
using System.IO;
using System.Text;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Encodings.Web;

enum TokenType
{
    EOF,
    LBRACE,    
    RBRACE,    
    LBRACKET,   
    RBRACKET,   
    COMMA,      
    COLON,     
    STRING,     
    NUMBER,     
    TRUE,
    FALSE,
    NULL
}

record Token(TokenType Type, string Lexeme);

class Lexer
{
    private readonly string _src;
    private int _i;

    public Lexer(string src) => _src = src;

    private bool End => _i >= _src.Length;
    private char Cur => End ? '\0' : _src[_i];
    private void Advance(int n = 1) => _i = Math.Min(_i + n, _src.Length);
    private void SkipWs() { while (!End && char.IsWhiteSpace(Cur)) Advance(); }

    public Token Next()
    {
        SkipWs();
        if (End) return new Token(TokenType.EOF, "");

        char c = Cur;
        switch (c)
        {
            case '{': Advance(); return new Token(TokenType.LBRACE, "{");
            case '}': Advance(); return new Token(TokenType.RBRACE, "}");
            case '[': Advance(); return new Token(TokenType.LBRACKET, "[");
            case ']': Advance(); return new Token(TokenType.RBRACKET, "]");
            case ',': Advance(); return new Token(TokenType.COMMA, ",");
            case ':': Advance(); return new Token(TokenType.COLON, ":");
            case '"': return ReadString();
            case '-':
            case >= '0' and <= '9': return ReadNumber();
            default: return ReadLiteral();
        }
    }

    private Token ReadString()
    {
        int start = _i++;
        while (!End && _src[_i] != '"')
        {
            if (_src[_i] == '\\') _i++;
            _i++;
        }
        _i++; 
        return new Token(TokenType.STRING, _src[start.._i]);
    }

    private Token ReadNumber()
    {
        int start = _i;
        if (Cur == '-') Advance();
        while (char.IsDigit(Cur)) Advance();
        if (Cur == '.')
        {
            Advance();
            while (char.IsDigit(Cur)) Advance();
        }
        if (Cur == 'e' || Cur == 'E')
        {
            Advance();
            if (Cur == '+' || Cur == '-') Advance();
            while (char.IsDigit(Cur)) Advance();
        }
        return new Token(TokenType.NUMBER, _src[start.._i]);
    }

    private Token ReadLiteral()
    {
        int start = _i;
        while (!End && char.IsLetter(Cur)) Advance();
        string word = _src[start.._i];
        return word switch
        {
            "true" => new Token(TokenType.TRUE, word),
            "false" => new Token(TokenType.FALSE, word),
            "null" => new Token(TokenType.NULL, word),
            _ => throw new FormatException($"Невідомий літерал '{word}'")
        };
    }
}

class Program
{
    static void Main(string[] args)
    {
        if (args.Length == 0)
        {
            Console.Error.WriteLine("Використання: dotnet run -- path\\to\\file.json");
            return;
        }

        string input = File.ReadAllText(args[0], Encoding.UTF8);
        var lexer = new Lexer(input);
        var tokens = new List<object>();

        while (true)
        {
            var t = lexer.Next();
            if (t.Type == TokenType.EOF) break;
            tokens.Add(new { type = t.Type.ToString(), lexeme = t.Lexeme });
        }
        string output = JsonSerializer.Serialize(
        tokens,
        new JsonSerializerOptions
            {
                WriteIndented = true,
                Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
            }
        );
            Console.WriteLine(output);
        }
}