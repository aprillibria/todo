using System;

namespace todo.Models
{
    public class UserAccount
    {
        public int Id { get; set; }
        public string Login { get; set; }
        public string RoleCode { get; set; }
        public string RoleTitle { get; set; }
        public DateTime CreatedAt { get; set; }

        public bool IsAdmin
        {
            get { return RoleCode == "admin" || RoleCode == "superadmin"; }
        }

        public bool IsSuperAdmin
        {
            get { return RoleCode == "superadmin"; }
        }
    }
}
