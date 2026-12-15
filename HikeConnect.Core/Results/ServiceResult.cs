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

    /// <summary>Результат операции: либо значение, либо причина отказа.</summary>
    public class ServiceResult<T>
    {
        public T? Value { get; private init; }
        public ServiceError Error { get; private init; }

        public bool IsSuccess => Error == ServiceError.None;

        public static ServiceResult<T> Ok(T value) => new() { Value = value };

        public static ServiceResult<T> Fail(ServiceError error) => new() { Error = error };
    }
}
