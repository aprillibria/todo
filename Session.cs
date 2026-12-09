using todo.Models;

namespace todo
{
    public static class Session
    {
        public static UserAccount Current { get; set; }
    }
}
