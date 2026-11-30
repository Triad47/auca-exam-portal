# Accounts and sign-in

This page lists the accounts you can sign in with, explains how real accounts are created, and covers passwords. For how to use each role once signed in, see the [user manual](user-manual.md).

## Demo accounts (Development only)

When the portal runs in **Development** on a developer's computer, it fills an empty database with demo data and these accounts. **They do not exist on a real server**: outside Development nothing is seeded, so these passwords cannot reach the live system.

Open **https://localhost:5001** and sign in with any of them.

### Staff and the main student

| Role | Name | Email | Password |
| --- | --- | --- | --- |
| Administrator | System Administrator | admin@auca.ac.rw | Admin@123 |
| Exam officer | Grace Uwase | officer@auca.ac.rw | Officer@123 |
| Lecturer | Jean Habimana | lecturer@auca.ac.rw | Lecturer@123 |
| Moderator | Esther Mukamana | moderator@auca.ac.rw | Moderator@123 |
| Invigilator | Patrick Niyonzima | invigilator@auca.ac.rw | Invig@123 |
| Student | Aline Iradukunda (25123) | student@auca.ac.rw | Student@123 |

### More students

24 more students, so classes, grading and results look real. Every one uses the password **Student@123**, and the email is the letter `s` followed by the student number.

| Student number | Name | Email |
| --- | --- | --- |
| 25124 | Eric Mugisha | s25124@auca.ac.rw |
| 25125 | Diane Uwimana | s25125@auca.ac.rw |
| 25126 | Kevin Ndayisaba | s25126@auca.ac.rw |
| 25127 | Claudine Mukeshimana | s25127@auca.ac.rw |
| 25128 | Olivier Habimana | s25128@auca.ac.rw |
| 25129 | Sandrine Ingabire | s25129@auca.ac.rw |
| 25130 | Patrick Nshimiyimana | s25130@auca.ac.rw |
| 25131 | Josiane Uwase | s25131@auca.ac.rw |
| 25132 | Yves Niyigena | s25132@auca.ac.rw |
| 25133 | Divine Umutoni | s25133@auca.ac.rw |
| 25134 | Emmanuel Hakizimana | s25134@auca.ac.rw |
| 25135 | Ange Mutoni | s25135@auca.ac.rw |
| 25136 | Fabrice Iradukunda | s25136@auca.ac.rw |
| 25137 | Clarisse Nyirahabimana | s25137@auca.ac.rw |
| 25138 | Thierry Mugabo | s25138@auca.ac.rw |
| 25139 | Grace Uwera | s25139@auca.ac.rw |
| 25140 | Jean Paul Twizeyimana | s25140@auca.ac.rw |
| 25141 | Aimee Kayitesi | s25141@auca.ac.rw |
| 25142 | Didier Bizimana | s25142@auca.ac.rw |
| 25143 | Esperance Mukamana | s25143@auca.ac.rw |
| 25144 | Samuel Ndikumana | s25144@auca.ac.rw |
| 25145 | Liliane Umuhoza | s25145@auca.ac.rw |
| 25146 | Christian Manzi | s25146@auca.ac.rw |
| 25147 | Nadine Uwamahoro | s25147@auca.ac.rw |

### What the demo data contains

* Three courses: **SENG 2111** Object Oriented Programming, **SENG 3215** Web Application Development, and **INSY 2312** Database Systems (deliberately without a lecturer, so the administrator has something to fix).
* Two rooms (**Main Hall**, 120 seats, and **Computer Lab 3**, 40 seats), questions at every stage of moderation, upcoming final exams, past exams with essays to grade, published midterm results, appeals waiting for a decision, and two students with extra time.
* A two hour **Practice test** for SENG 3215, so you can try the exam room: sign in as any student and select **Open exam**. The portal creates one when it starts and no practice test has run in the last day, already open for 20 minutes. If the last one has ended, sign in as the exam officer and schedule a new session, or start again with fresh demo data (below).

### A quick tour

1. **Student:** sign in as `s25130@auca.ac.rw`, open the practice test, answer a few questions and look at **Review and submit**.
2. **Invigilator:** in a different browser (or a private window), sign in as `invigilator@auca.ac.rw`, open **Live sessions**, then **Monitor session**. You see the student's status change live.
3. **Lecturer:** sign in as `lecturer@auca.ac.rw`, open **Grading** and select **Grade next essay**.
4. **Exam officer:** sign in as `officer@auca.ac.rw`, open **Appeals** and decide one, or open a session's **Results**.
5. **Administrator:** sign in as `admin@auca.ac.rw` and open **Settings** and **Users**.

To start again with fresh demo data, delete the `auca_exam_portal` database in SSMS (or run `dotnet ef database drop --force -p src/AucaExamPortal.Infrastructure -s src/AucaExamPortal.Web`) and start the portal. See the README for details.

## Real accounts (on the university's server)

### The first administrator

A new server has no accounts at all. The first administrator is created from two settings, read once at start-up:

| Setting | Meaning |
| --- | --- |
| `Bootstrap__AdminEmail` | Email address of the first administrator |
| `Bootstrap__AdminPassword` | Their starting password |

Set them, start the portal, sign in, and **remove `Bootstrap__AdminPassword` from the configuration straight away**. Then change the password in **Account settings**. Deployment details are in [deployment.md](deployment.md).

### Everyone else

The administrator creates every other account under **Users**, then **Add user**: full name, AUCA email address, role, student number for students, and a starting password. There is no self sign-up, so only people the university adds can use the portal.

Each account has exactly one role. Administrators can also work as every staff role; nobody else can switch roles.

## Passwords

* At least **8 characters**, with a capital letter, a small letter, a number and a symbol. The administrator can raise the minimum length under **Settings**, then **Sign-in security**.
* Not allowed: "AUCA" anywhere, your own name or student number, or a common word dressed up with a capital and numbers, such as *Password@2026* or *Welcome1!*.
* **5 wrong attempts** for one account from one computer or network pause that account there for **10 minutes**. Someone on another network can still sign in, so nobody can keep a student out of an exam by typing wrong passwords.
* **20 wrong attempts** from anywhere lock the account for **10 minutes**. A password reset by the administrator ends the lock at once.
* **Changing your own password:** select your name at the top right, then **Account settings**.
* **Forgotten password:** ask the administrator. They open you under **Users** and select **Reset password**, which shows them a temporary password once. After signing in with it, the portal opens **Account settings** and asks for a new password before anything else. New accounts work the same way.
* **Someone leaves:** the administrator selects **Deactivate account** on their page. They are signed out within a minute and see *This account has been deactivated* if they try again. **Reactivate account** reverses it.

## Two step sign in

Administrators and exam officers sign in with a password and a 6 digit code from an authenticator app (such as Microsoft Authenticator or Google Authenticator). The first time they sign in, the portal opens **Two step sign in** and shows a code to scan. After that, every sign in asks for the code. Anyone else can turn it on from the account menu.

When it is turned on, the portal shows 10 recovery codes once. Each signs in once instead of the app; keep them somewhere safe. Someone who lost both their phone and their codes asks another administrator to reset their password, which also resets two step sign in.

In Development (the demo) it is off, so the demo accounts sign in with a password only. On a real server it is on; `SignIn__RequireTwoFactorForStaff=false` turns it off, which is not recommended.

## Keeping accounts safe

* Never share a password, and never send one by email or message. Give starting and temporary passwords in person or by phone.
* Use a different password for the portal than for anything else.
* Sign out on shared computers. Closing the browser also signs you out, because the portal never keeps you signed in after that.
* The demo passwords on this page are public. Never use them on a real server.
