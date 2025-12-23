# BBB
### Board-games library and management system
### Team 20

### E-mail verification and return reminders
BRANCH: origin/individual-extension/Gaja-Gasparaityte

**1. Set env variables**
For SendGrid:
$Env:SENDGRID_API_KEY = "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"

For e-mail validation token:
$Env:EMAIL_VERIFICATION_SECRET= "9574d2ad5619da2221f734c41d2bda268aca100e31f7d81c8209d1b01a88602d"

**2. Try to register and verify your new user**

Navigate to register page (Log in >> Don't have an account? Register here!)
1. Insert your username
2. Insert your student e-mail
3. Insert a password
4. Check your e-mail for the verification link (student e-mail might be anywhere because of the Microsoft Defender, check: https://security.microsoft.com.mcas.ms/quarantine (it might take a few minutes to appear), if you mingle with code and insert your personal e-mail in the EmailService method in the AccountController (userEmail), then check your spam folder)
5. Log in (you can also try to log in before verifying the e-mail, but you will not be able to)


**3. Try borrowing games and get reminders to return them**
For feature showcasing purposes, the conditions in the BackgroundController can be set to send e-mails to users whom borrowed games (BorrowDate) more than 1 minute ago and that the background job should run every 30 seconds. 

Navigate to Log In
1. Insert your username
2. Insert your password
3. When logged in, press on the borrow button of some boardgames in the Home page (wait for the admin to approve your borrowing request)
4. When approved, the boardgames will appear in your "Account" page (found on the side bar)
5. The background task will be running while the application is up and checking if the games in the borrowed list meet the conditions for requiring sending a reminder e-mail to the borrower
6. If so, you will receive an e-mail to your inbox. Just like with the first feature, because we are working with student e-mails because we wanted to ensure that only students with active student e-mails could borrow games, we are requiring student e-mails, but an organizational domain has a lot of security implemented to protect it. Thus this email might be anywhere because of the Microsoft Defender, check: https://security.microsoft.com.mcas.ms/quarantine (it might take a few minutes to appear).










**Default users**
**Admin**

1.  > admin  
        admin

1. > mario  
    mariopass

**Basic user**

1. >luigi  
    luigipass

1. > user  
    user
