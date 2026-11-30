namespace Incursa;

/// <summary>Parses richer RFC mailbox forms using MimeKit.</summary>
public static class MimeKitEmailParser
{
    /// <summary>Parses a mailbox and returns its canonical Incursa email value.</summary>
    public static EmailAddress Parse(string value)
    {
        if (string.IsNullOrWhiteSpace(value)) throw new ArgumentException("Value cannot be null or whitespace.", nameof(value));
        var mailbox = MimeKit.MailboxAddress.Parse(value);
        return EmailAddress.From(mailbox.Address);
    }
}
