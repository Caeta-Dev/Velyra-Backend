namespace Velyra.Domain.Enums;

public enum TipoEventoAuditoria
{
    LoginRealizado,
    LoginFalhou,
    RefreshTokenUtilizado,
    RefreshTokenRecusado,
    LogoutRealizado,
    EmailVerificado,
    DoisFatoresValidado,
    AcessoNegado,
    RegistroCriado,
    RegistroAtualizado,
    RegistroExcluido
}
