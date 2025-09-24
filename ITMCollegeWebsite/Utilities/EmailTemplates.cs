namespace ITMCollegeWebsite.Utilities
{
    public static class EmailTemplates
    {
        public static string ApplicationConfirmation(string studentId, string firstName)
            => $"<p>Dear {firstName},</p><p>Your application has been received. Your StudentID is <b>{studentId}</b>.</p>";

        public static string Accepted(string firstName, string studentId)
            => $"<p>Congratulations {firstName},</p><p>Your application is <b>ACCEPTED</b>. StudentID: <b>{studentId}</b>. Please select subjects and proceed to payment.</p>";

        public static string Rejected(string firstName)
            => $"<p>Dear {firstName},</p><p>We regret to inform you your application was not successful.</p>";

        public static string NeedInfo(string firstName, string note)
            => $"<p>Dear {firstName},</p><p>We need additional information:</p><blockquote>{note}</blockquote>";

        public static string EnrollmentSuccess(string firstName)
            => $"<p>Dear {firstName},</p><p>Welcome to ITM College! Your enrollment is confirmed. Please find timetable PDF and ICS attached.</p>";
    }
}


