namespace HikeConnect.Core.Dtos
{
    public class SetUserRoleRequest
    {
        public string Role { get; set; } = string.Empty;
        public bool Assign { get; set; }
    }
}
