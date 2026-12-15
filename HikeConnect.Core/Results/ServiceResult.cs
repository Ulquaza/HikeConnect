namespace HikeConnect.Core.Results
{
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
