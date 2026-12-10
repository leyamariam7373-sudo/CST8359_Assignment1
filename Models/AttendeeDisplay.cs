namespace CST8359_Assignment1.Models
{
    public static class AttendeeDisplay
    {
        // "attendee@test.com" becomes "attendee"; normal names stay unchanged
        public static string PublicName(string name)
        {
            var at = name.IndexOf('@');
            return at > 0 ? name[..at] : name;
        }
    }
}