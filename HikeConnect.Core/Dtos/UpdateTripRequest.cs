namespace HikeConnect.Core.Dtos
{
    /// <summary>
    /// Редактируемые поля похода (Р7 3.2: update(request) меняет только данные похода).
    /// Статус, автор и дата создания через API не меняются.
    /// </summary>
    public class UpdateTripRequest
    {
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public DateTime StartAt { get; set; }
    }
}
