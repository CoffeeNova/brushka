namespace Brushka.Notifications.Contracts.Email;

public interface IEmailNotifications
{
    void QueueVerificationEmail(VerificationEmail email);

    void QueueAccountExistsNotice(AccountExistsNotice notice);
}
