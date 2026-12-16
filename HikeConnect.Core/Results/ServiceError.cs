namespace HikeConnect.Core.Results
{
    /// <summary>Причина неуспеха доменной операции; контроллеры отображают её в HTTP-статус.</summary>
    public enum ServiceError
    {
        None = 0,
        NotFound = 1,
        Forbidden = 2,
        Conflict = 3,
        BadRequest = 4
    }
}
