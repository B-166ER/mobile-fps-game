using MFPS.ULogin;
using MFPSEditor;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Networking;
using Debug = UnityEngine.Debug;

public class ULoginDocumentation : TutorialWizard
{

    //required//////////////////////////////////////////////////////
    private const string ImagesFolder = "login-pro/editor/";
    private readonly NetworkImages[] m_ServerImages = new NetworkImages[]
    {
        new() {Name = "https://www.awardspace.com/images/web_hosting_v2_04.jpg",Type = NetworkImages.ImageType.Custom},
        new() {Name = "img-1.jpg", Image = null},
        new() {Name = "img-2.jpg", Image = null},
        new() {Name = "img-3.png", Image = null},
        new() {Name = "img-5.jpg", Image = null},
        new() {Name = "img-6.jpg", Image = null},
        new() {Name = "img-7.jpg", Image = null},
        new() {Name = "img-8.jpg", Image = null},
        new() {Name = "img-9.jpg", Image = null},
        new() {Name = "img-10.jpg", Image = null},
        new() {Name = "img-11.jpg", Image = null},
        new() {Name = "img-12.jpg", Image = null},
        new() {Name = "img-13.png", Image = null},
        new() {Name = "img-14.png", Image = null},
        new() {Name = "img-15.png", Image = null},
        new() {Name = "img-16.png", Image = null},
        new() {Name = "img-17.png", Image = null},//16
        new() {Name = "img-18.png", Image = null},
        new() {Name = "img-19.png", Image = null},
        new() {Name = "img-20.png", Image = null},
        new() {Name = "img-21.png", Image = null},
        new() {Name = "img-22.png", Image = null},
    };
    private readonly GifData[] AnimatedImages = new GifData[]
   {
        new() { Path = "lsp-cd-1.gif" },
        new() { Path = "lsp-uffz-2.gif" },
   };
    private readonly Steps[] AllSteps = new Steps[] {
    new() { Name = "Required", StepsLenght = 0 , DrawFunctionName = nameof(DrawRequire)},
    new() { Name = "Hosting SetUp", StepsLenght = 3  , DrawFunctionName = nameof(DrawHosting)},
    new() { Name = "ULogin SetUp", StepsLenght = 4  , DrawFunctionName = nameof(DrawULogin)},
    new() { Name = "Admin Panel", StepsLenght = 3  , DrawFunctionName = nameof(DrawAdminPanel),
    SubStepsNames = new string[] { "Admin Panel", "Player Operations", "DataBase Health" } },
    new() { Name = "Email Confirmation", StepsLenght = 3  , DrawFunctionName = nameof(DrawEmailConfirmation),
    SubStepsNames = new string[] { "Email Set Up" , "SMTP Set Up", "Test Email" } },
    new() { Name = "Security", StepsLenght = 0  , DrawFunctionName = nameof(SecurityDoc)},
    new() { Name = "Photon Authentication", StepsLenght = 0  , DrawFunctionName = nameof(PhotonAuthDoc)},
    new() { Name = "Version Checking", StepsLenght = 0 , DrawFunctionName = nameof(DrawVersionChecking) },
    new() { Name = "Account Roles", StepsLenght = 0  , DrawFunctionName = nameof(AccountRoleDoc)},
    new() { Name = "SSL Certificate", StepsLenght = 0  , DrawFunctionName = nameof(SSLCertificateDoc)},
    new() { Name = "Common Problems", StepsLenght = 0  , DrawFunctionName = nameof(DrawCommonProblems)},
    new() { Name = "Installation Service", StepsLenght = 0  , DrawFunctionName = nameof(InstallationServiceDoc)},
    new() { Name = "Diagnostic", StepsLenght = 0  , DrawFunctionName = nameof(DiagnosticDoc)},
    };
    //final required////////////////////////////////////////////////

    EditorSpinnerGUI spinner;
    public bool isLoadingWWW = false;
    public HostingType hostingType = HostingType.None;
    public string mysqlHost;
    public string mysqlUser;
    public string mysqlPass;
    public string mysqlDB;
    // public ULoginFileUploader fileUploader;
    public enum HostingType
    {
        None,
        Awardspace,
        DirectAdmin,
        CPanel,
        InfinityFree,
    }

    public override void OnEnable()
    {
        base.OnEnable();
        base.Initizalized(m_ServerImages, AllSteps, ImagesFolder, AnimatedImages);
        GUISkin gs = Resources.Load<GUISkin>("content/MFPSEditorSkin") as GUISkin;
        if (gs != null)
        {
            base.SetTextStyle(gs.customStyles[2]);
        }
        FetchWebTutorials("login-pro/tuts/");
        spinner = new EditorSpinnerGUI();
        spinner.Initializated(this);
    }

    public override void WindowArea(int window)
    {
        AutoDrawWindows();
    }

    void DrawRequire()
    {
        allowTextSuggestions = true;
        DrawText("ULogin Pro System allows the players to authenticate so they can save and load their game progress and other data through sessions, to allow this, all these data are stored in an external database hosted in your own server, accessing it through the server-side REST API written in PHP and Mysql.");
        DrawText("In order to setup ULogin Pro you need:");
        DrawHorizontalColumn("Domain", "domain is the address where Internet users can access your website or hosting files, for example: <i>lovattostudio.com</i>, you can use your server IP too but is not recommended.");
        DrawHorizontalColumn("Hosting Space", "an online server to host your web files, this can be a dedicated server, shared server, VPS, etc...");
        DrawHorizontalColumn("FTP Client", "stands for File Transfer Protocol. Using an FTP client is a method to upload, download, and manage files on our server, there are some free third party program" +
            " or optional some hosting services provide a admin panel for this.");
        DrawNote("<b>For some platforms like iOS and Android, a valid SSL Certificated is required to use HTTPS for secure connections</b>; although in these platforms are required, it is highly recommended, almost imperative, that you acquire an SSL certificate for your server domain/IP before releasing your game in any platform for security reasons.");
        DrawText("if you have or had a website, you may be familiar with these requirements, if not, you'll learn how to acquire them even for free.\n  \n<b>Although we are going to give you a free alternative for the hosting provider in this tutorial</b>, is recommended that if you can pay for a hosting/server plan, you do it, since free plans offer very limited server resources which may not be suitable for a production-ready game, plus some platform and feature required an SSL certificate for your domain which the free hostings plans doesn't count with.");

        DrawWebPanelOptions();
    }

    void DrawWebPanelOptions()
    {
        DrawText("<b><size=14>HOSTING PANEL</size></b>\n \nBefore continuing, this tutorial comes with the steps to setup correctly ULogin Pro in some specific hosting panels, if you are using a different hosting panel not listed here, don't worry, most dashboards simply have a different UI but the name of the tools/options should be the same or at least similar.\n \n<b>Select the guide for the hosting panel you will like to follow:</b>");

        var obr = EditorGUILayout.BeginHorizontal("box", GUILayout.Height(110));
        {
            GUILayout.Space(10);
            var ir = GUILayoutUtility.GetRect(GUIContent.none, GUIStyle.none, GUILayout.Width(128), GUILayout.Height(64));
            GUI.DrawTexture(ir, GetServerImage("awardspace.png"));
            GUILayout.Space(10);
            GUILayout.Label("<b><size=14>Awardspace</size></b> <i>(Free)</i>\n \nFree hosting plan with a free subdomain, limited resources, good for the development phase or low-profile games.", Style.TextStyle);
            GUILayout.Space(10);
        }
        EditorGUILayout.EndHorizontal();

        if (GUI.Button(obr, GUIContent.none, GUIStyle.none))
        {
            hostingType = HostingType.Awardspace;
            if (windowID == 0) NextStep();
        }

        obr = EditorGUILayout.BeginHorizontal("box", GUILayout.Height(110));
        {
            GUILayout.Space(10);
            var ir = GUILayoutUtility.GetRect(GUIContent.none, GUIStyle.none, GUILayout.Width(128), GUILayout.Height(64));
            GUI.DrawTexture(ir, GetServerImage("direct-admin.png"));
            GUILayout.Space(10);
            GUILayout.Label("<b><size=14>Direct Admin</size></b>\n \nEasy to use with plans that start from $2.50 per month, SSD, fast TTFB, free unlimited SSL certificate, and independent mail server.\n \nBest starting plan.", Style.TextStyle);
            GUILayout.Space(10);
        }
        EditorGUILayout.EndHorizontal();

        if (GUI.Button(obr, GUIContent.none, GUIStyle.none))
        {
            hostingType = HostingType.DirectAdmin;
            if (windowID == 0) NextStep();
        }
    }

    void DrawHosting()
    {
        if (hostingType == HostingType.None)
        {
            DrawWebPanelOptions();
            return;
        }
        if (hostingType == HostingType.Awardspace)
        {
            if (subStep == 0)
            {
                /* DrawText("Like I said before, you need a web hosting in order to use ULogin Pro, if you already have one and you know how to upload files to your server you can skip this step.");
                 DrawText("there are a lot of web hosting services around the Internet where you can register a domain and use hosting space, the majority of these offers only paid plans, but there are someones that offer free accounts with limitations, of course, you can use these free features in your game development phase and upgrade to a better plan when you release your game.");
                 DrawText("In this tutorial I will use a Hosting Provider that offers a relative good free hosting plan, it's called <b>Awardspace</b>, you can check their website here:");
                 if (DrawImageAsButton(GetServerImage(0)))
                 {
                     Application.OpenURL("https://www.awardspace.com/?id=AW-16015-0");
                 }*/
                DrawSuperText("To use ULogin Pro's Web API, you’ll need a server to host and serve the necessary backend files. You have plenty of options—ranging from self-hosted machines to scalable cloud services and everything in between. The only requirement is that the server must be able to serve files online and support <b>PHP</b> and <b>MySQL</b>.\n\nIn this guide, we’ll use a <b>shared hosting server from awardspace.com</b>. They offer a free plan that works well for development and testing. If you prefer, you can also choose one of their paid plans for more features and fewer limitations.\n\nLet’s begin by creating an account on their website. Click the link below to get started:\n\n<?link=https://www.awardspace.com/?id=AW-16015-0>awardspace.com</link>");
                DrawText("Open the website from the above link, and then <b>create a new account</b>, once they ask you to select a plan select the free plan option or the plan that you prefer.");
                DrawText("After completing the account registration, you should see this dashboard:");
                DrawServerImage(1);
                DrawText("If you are on the same page, continue with the next step.");
            }
            else if (subStep == 1)
            {
                DrawText("<b><size=16>REGISTER A DOMAIN</size></b>");
                DrawText("Now you need to register a domain, for it go to <i>(in the website dashboard menu)</i> <b>Hosting Tools ➔ Domain Manager</b>:");
                DrawImage(GetServerImage(2));
                DownArrow();
                DrawText("Now if you have the a free plan you need to select <b>Register a Free Subdomain</b> or if you have a free plan but wanna have a custom domain like .com,.net,.uk, etc... <i>(Recommended)</i> you can use <b>Register a Domain</b> option and purchase it, but in this tutorial I will use only free alternatives, it is all up to you. So write your domain name in the input field like for example: <i>mygametest</i> and click on <b>Create</b>.");
                DrawImage(GetServerImage(3));
                DrawText("If the domain is available to register, you will see other steps to complete the registration, so just follow them until the registration is complete, just be sure to not select any paid feature that they may offer <i>(unless you want it)</i>.");
                DownArrow();
                DrawText("Now that you have the hosting and domain name ready you can upload files to your server space, but more on that later.");
            }
            else if (subStep == 2)
            {
                DrawText("<b><size=16>CREATE DATABASE</size></b>");
                DrawText("Now you have to create a database instance and the database tables to store the users and game data.");
                DrawText("Go to <b>Hosting Tools ➔ MySQL DataBases</b>, in the loaded page you will see a form to create the database, simply set the database name and a password, for the name you can simply set something like \"game\" and a secure password, and then click on the <b>Create DataBase</b> button");
                DrawImage(GetServerImage(5));
                DownArrow();
                DrawText("Good, now you have your web hosting and database ready!, continue with the next step to set up ULogin");
            }
        }
        else if (hostingType == HostingType.DirectAdmin)
        {
            if (subStep == 0)
            {
                DrawText("Like I said before, you need a web hosting in order to use ULogin Pro, if you already have one and you know how to upload files to your server you can skip this step.");
                DownArrow();
                DrawText("For this guide, we are going to use a paid hosting plan that offers all we need to set up ULogin Pro, this hosting plan comes with <b>DirectAdmin</b> hosting panel which we are going to use in this tutorial for reference, keep in mind that UI could be look different from the images here if the panel gets update but you should be able to find the options with the same name anyway.");

                DrawText("To acquire this hosting plan for a cheap price, we can use the starter plan from <b>InterServer</b> here:");
                Space(10);
                using (new CenteredScope())
                {
                    if (GUILayout.Button("InterServer Hosting Plan", MFPSEditorStyles.EditorSkin.customStyles[11], GUILayout.Height(30), GUILayout.Width(200)))
                    {
                        LovattoStats.SetStat("interserver-aff", 1);
                        Application.OpenURL("https://www.interserver.net/r/570746");
                    }
                }

                DownArrow();
                DrawText("Open the hosting website from the above link, and then purchase the started plan or the plan you prefer.\n \nIn the purchase process, you may be asked to register a domain name, <b>this is optional and only needed if you want to pay for a custom domain name or use SSL in your domain, otherwise the free subdomain</b> included in the plan is good to go, so if you don't want to pay for a custom domain simply type anything in the domain name input field and select <b>No</b> in the register toggle.\n \nOnce you purchase the plan and receive the confirmation by email you can login into your hosting panel by <i>(in the InterServer site)</i> going to web hosting tab > find your purchase hosting in the list > next to it <i>(at the far right)</i> you should see a small \"setting\" button, click on it and you should see something like this:");
                DrawServerImage("img-27.png");
                DrawText("Click on the <b>Login to DirectAdmin</b> button and you will be redirected to the hosting panel that should look similar to this");
                DrawServerImage("img-28.png");
                DrawText("If you are on the same page, continue with the next step.");
            }
            else if (subStep == 1)
            {
                DrawText("<b><size=16>Active SSL</size></b>\n \n<b><i>This can only be done if you purchased a custom domain name along with the plan.</i></b>\n \nAs mentioned before some platforms and features require an SSL certificate for secure connections over HTTPS, you can active this certificate for your custom domain by selecting the <b>SSL Certificates</b> option in the DirectAdmin panel > select the <b>Get automatic certificate from ACME Provider</b> option in the tab menu > leave the default values <i>(unless you want to change something and you know what are you doing)</i> > click on the <b>Save</b> button.");
            }
            else if (subStep == 2)
            {
                DrawText("<b><size=16>CREATE DATABASE</size></b>");
                DrawText("Now you have to create a database instance and the database tables to store the users and game data.");
                DrawText("For it, in the DirectAdmin panel go to the <b>MySQL Management</b> option");
                DrawServerImage("img-29.png", TextAlignment.Center);
                DrawText("This will redirect you to a page where you will see the button <b>CREATE NEW DATABASE</b> in the top far right of page, click on it.");
                DrawServerImage("img-30.png", TextAlignment.Center);
                DrawText("On the new page, you will have a few fields where you have to set a name for the database, it can be anything you want, e.g <b><i>gamedb</i></b>, you can also set the same name for the <b>Database User</b> field or you can change it for a different one.\n \nAfter this, you should see another field to set a password for the database, set your password, then click on the <b>CREATE DATABASE</b> button");
                DrawServerImage("img-31.png");
                DrawText("If the database is created, you will see a message like this:");
                DrawServerImage("img-32.png");
                DrawText("<b>Copy that information since you will need it later</b>, <i>you can select it just like in the screenshot above and then copy the text and paste it into any Notepad for later.</i>");
                DownArrow();
                DrawText("Good, now you have your web hosting and database ready!, continue with the next step to set up ULogin");
            }
        }
        else if (hostingType == HostingType.InfinityFree) DrawHostingInfinityFree();
    }

    private void DrawHostingInfinityFree()
    {
        if (subStep == 0)
        {
            DrawSuperText("To use ULogin Pro's Web API, you’ll need a server to host and serve the necessary backend files. You have plenty of options—ranging from self-hosted machines to scalable cloud services and everything in between. The only requirement is that the server must be able to serve files online and support <b>PHP</b> and <b>MySQL</b>.\n \n\nIn this guide, we’ll use a <b>shared hosting server from infinityfree.com</b>. They offer a free plan that works well for development and testing. If you prefer, you can also choose one of their paid plans for more features and fewer limitations.\n \n\nLet’s begin by creating an account on their website. Click the link below to get started:\n\n<?link=https://www.infinityfree.com>infinityfree.com</link>");
            DrawSuperText("On the InfinityFree website, create a new account if you don’t already have one. You’ll find the <b>Sign Up</b> or <b>Register</b> option in the top menu. Click it to go to the registration page and fill out the required information.\n \n\nAfter submitting the form, you may be asked to verify your email address—this depends on the registration method you chose. Once your account is created and verified, you should be automatically redirected to the <b>InfinityFree dashboard</b>. If not, you can manually access it by clicking here:\n\n<?link=https://dash.infinityfree.com/>https://dash.infinityfree.com/</link>");
            DrawText("Once in the dashboard page, you need to create a hosting account, for it, go to the <b>'Accounts'</b> tab in the navigation menu, and then click in the <b>'Create Account'</b> buttom as shown in the image below.");
            DrawServerImage("img-41.png");
            DrawText("After clicking the <b>Create Account</b> button, you’ll be shown a list of hosting plans, including a <b>free plan</b> option. Which plan you choose is up to you, but for this guide, we’ll go with the <b>free plan</b>, which is suitable for the development phase of your game.\n\nHowever, keep in mind that the free plan comes with many limitations—one of the most important being the inability to use email-related features in ULogin Pro. Because of this, we <b>don’t recommend using the free plan for production</b>. If you want to unlock all features of ULogin Pro while staying with this hosting provider, you’ll need to upgrade to one of their <b>paid plans</b>.");
        }
        else if (subStep == 1)
        {
            DrawText("Once you've selected a hosting plan, you'll be asked to choose a <b>subdomain name</b> (this applies if you're using the free plan). Enter a name of your choice and select one of the available free domain options. Then, click the <b>Check Availability</b> button.\n\nIf the subdomain is available, you'll be taken to another form where you’ll need to provide a few more details—<b>only the password field is essential</b> here. Fill out the form and click <b>Create Account</b>.");
            DrawServerImage("img-42.png");
            DrawText("After that, you’ll see a confirmation message letting you know that your account is being created. This process may take a few minutes. Once it's done, you'll be automatically redirected to your hosting account dashboard.");
        }
        else if (subStep == 2)
        {
            DrawText("Once you're in the account dashboard, you can create a <b>MySQL database</b>. To do this, navigate to the <b>MySQL Databases</b> option in the left-hand menu.");
            DrawServerImage("img-43.png");
            DrawText("On the <b>MySQL Databases</b> page, click the <b>Create Database</b> button. You’ll be prompted to enter a name for your database—it can be anything you like. For example, we'll use something simple like `<b>game_db</b>`, but feel free to choose your own name.\n \n\nOnce you've entered the name, click <b>Create Database</b> again to confirm. That’s it—your database is now ready.\n \n\nWith the database created, we now have everything we need to host the ULogin Pro backend files. In the next section, we’ll walk through how to upload and set up those files.");
        }
    }

    int checkID = 0;
    public string unformatedURL = "";
    public string formatedURL = "";
    public string domainStr = "";
    void DrawULogin()
    {
        if (hostingType == HostingType.None)
        {
            DrawWebPanelOptions();
            return;
        }
        if (hostingType == HostingType.Awardspace)
        {
            if (subStep == 0)
            {
                DrawText("Now that you have all the necessary, it's time to set up the ULogin Pro files.\n \nThe first thing that you need to do is upload the PHP scripts in a directory of your web hosting space, These PHP scripts allow the communication from the game client to your server, the server-side scripts handle all the Database communication with the information received from the client.\n \nBut before uploading the scripts you have to set up some information regarding your database instance and your game in one of the PHP scripts.");
                DrawText("<b>Open</b> the script called <b>bl_Common.php</b> from the ULogin Folder located at <i>Assets ➔ Addons ➔ ULoginSystemPro ➔ Content ➔ Scripts ➔ Php➔*</i>, you can open it with any Text Editor program.");
                DrawServerImage("img-8.png");
                DownArrow();
                DrawText("In that script, you need to set your database credentials that is used to establish a connection with the database.\n \nTo obtain that information depends on where the database is hosted, if you are using Awardspace you can find that information in <b>Hosting Tools ➔ MySQL DataBase</b> ➔ in the new page click on the button under <b>Options</b> ➔ Information ➔ database information will display like this:");
                DrawServerImage("img-9.png");
                DownArrow();
                DrawText("Now in <b>bl_Common.php</b> you need set the database information like this");
                DrawHorizontalColumn("HOST_NAME", "The name of your host, get it from the database info in the hosting page");
                DrawHorizontalColumn("DATA_BASE_NAME", "The name the database, get it from the database info in the hosting page");
                DrawHorizontalColumn("DATA_BASE_USER", "The user name of the database, in Awardspace this is the same as the database name");
                DrawHorizontalColumn("DATA_BASE_PASSWORLD", "The password that you set when create the database");
                DrawHorizontalColumn("SECRET_KEY", "Set a custom 'password' key, that just work as a extra layer of security to prevent others can execute the php code, is <b>Highly recommended that you set your own secret key</b>, just make sure to remember it since you will need it in the next step.");
                DrawHorizontalColumn("ADMIN_EMAIL", "Your server email from where 'Register confirmation' will be send (Only require if you want use confirmation for register), <b>NOTE:</b> this email need to be configure in your hosting, in Awardspace you can create a " +
                    "email account in <b>Hosting Tools -> E-mail Account</b>.");
                DrawText("So after you set all the info, your script should look like this <i>(with your own database credentials of course)</i>");
                DrawImage(GetServerImage(21));
                DrawText("Don't forget to save the changes in the script.");
            }
            else if (subStep == 1)
            {
                DrawText("Now the next step is upload the server side scripts (.php, .sql and .xml) to your hosting space directory.\n\nLets explain first in what consist a directory first, very short, let say your registered domain is <color=#79D3FFFF>myexampledomain.com</color>, that is the root of your domain address/URL, now you can create subfolders in that domain to extend the address, so if you create a folder called <i>phpfiles</i> then the address to point to that folder will be <color=#79D3FFFF>myexampldomain.com/phpfiles/</color> if you create another folder inside this you simple add the folder name plus a right-slash at the end.");

                DrawHyperlinkText("Now to manage your folders/domain directory and upload files to it you need an FTP Client, since some web hosting file uploaders don't support nested folders uploads we have to use <b>FileZilla FTP Client</b> to upload our files to our server, FileZilla is free software, you can download it here: <link=https://filezilla-project.org/>https://filezilla-project.org/</link> or use your preferred FTP Client program.\n\n<b>Download the FTP Client</b> not the FTP Server.\n\nOnce you download it -> install it following the installation wizard of the program -> then <b>Open</b> it.\n\nNow to be able to upload the files using this tools you need to set your FTP Credentials, all web hostings provide these credentials in their panel/dashboard, in Awardspace you can find these credentials in: <b>Hosting Tools -> FTP Manager</b>");
                DrawServerImage(16);
                DownArrow();
                DrawText("There you will see a form to create a FTP account, fill the required info and click on <b>Create FTP Account</b> button");
                DrawServerImage(17);
                DownArrow();
                DrawText("After this below that box you'll see the FTP Account section, there you should see the FTP account that you just create, click on the <i><b>settings</b></i> button on the right side of your FTP account -> then select the <b>Information</b> tab, there you will see your FTP account credentials with which you can access to your server:");
                DrawServerImage(18);
                DrawText("Now open FileZilla and at the top of the menu you will see the fields to insert your FTP credentials, insert the credentials showing in your hosting, in Awardspace, they are the ones that you just open above, once you insert the credentials click on the <b>Quickconnect</b> button, if the credentials are correct you should see a message like <i><b>Directory listing of \"/\" successful</b></i>, if that's so then you are ready to upload the files.");
                DrawServerImage(19);
                DownArrow();
                DrawText("So now on the FileZilla in the <b>Remote Site side panel</b> you should see a directory folder with at least a folder in it, open the folder <b>that has your domain name</b> -> now with the root directory open you have two options: upload the scripts files right there in the root or created a sub directory to be more organized, I recommend create a subfolder , for it simple right click on the window -> Create directory -> in the popup window that will appear set the folder name as you want, for this tutorial I will create two nested folders: <b>mygame -> php</b> <i>where I'll upload my files)</i>");
                DrawAnimatedImage(0);
                DrawText("With the created folder open you have to upload the ULogin Pro server files, for it in the Unity Editor go to the folder located at: <i><b>Assets -> Addons -> ULoginSystemPro -> Content -> Scripts-> Php</b></i> select one of the script on that folder -> Right Mouse Click over it -> Show on Explorer.");
                DrawServerImage(15, TextAlignment.Center);
                DrawText("Now in the OS window explorer <b>select ALL the files including the vendor and templates folders</b> <i><size=10><color=#76767694>(without the .meta files)</color></size></i> and drag them in the <b>Remote Site</b> panel on <b>FileZilla</b>");

                using (new CenteredScope())
                {
                    if (Buttons.OutlineButton("CLICK HERE TO AUTOMATICALLY SELECT THE FILES", Color.yellow))
                    {
                        Selection.activeObject = null;
                        SelectLocalServerFiles();
                    }
                }
                Space(12);

                DrawAnimatedImage(1);
                DrawNote("Since version 2.0.0 make sure to upload the <b>vendor and templates</b> folder.");
                DownArrow();
                DrawText("Once all scripts are uploaded, copy the URL from the <b>Remote Site</b> directory field <i>(on FileZilla)</i>");
                DrawServerImage(20);
                DrawText("This is just the directory to your files folder container, you have to format it to a working URL  by adding the <i>HTTP</i> or <i>HTTPS</i> prefix, for it simply paste in the field below the URL that you copy from the FTP Client and then click on the <b>Format</b> button, after this check that URL is correct and click on the <b>Assign URL</b> button.");

                GUILayout.BeginHorizontal();
                {
                    GUILayout.Space(100);
                    if (string.IsNullOrEmpty(formatedURL))
                    {
                        unformatedURL = EditorGUILayout.TextField(unformatedURL);
                        GUI.enabled = !string.IsNullOrEmpty(unformatedURL);
                        if (GUILayout.Button("Format", EditorStyles.toolbarButton, GUILayout.Width(100)))
                        {
                            string url = unformatedURL;
                            if (url.StartsWith("/"))
                            {
                                url = url.Remove(0, 1);
                                url = $"http://www.{url}";
                            }
                            else if (!url.StartsWith("http"))
                            {
                                url = $"http://www.{url}";
                            }

                            if (!url.EndsWith("/"))
                            {
                                url += "/";
                            }
                            formatedURL = url;
                            GUI.FocusControl(null);
                            Repaint();
                        }
                    }
                    else
                    {
                        GUILayout.Label(EditorGUIUtility.IconContent("Collab").image, GUILayout.Width(20));
                        formatedURL = EditorGUILayout.TextField(formatedURL);
                        GUI.enabled = !string.IsNullOrEmpty(formatedURL);
                        if (GUILayout.Button("Assign URL", EditorStyles.toolbarButton, GUILayout.Width(100)))
                        {
                            bl_LoginProDataBase.Instance.PhpHostPath = formatedURL;
                            EditorUtility.SetDirty(bl_LoginProDataBase.Instance);
                            Selection.activeObject = bl_LoginProDataBase.Instance;
                            EditorGUIUtility.PingObject(bl_LoginProDataBase.Instance);

                            PlayerSettings.insecureHttpOption = InsecureHttpOption.AlwaysAllowed;
                            AssetDatabase.SaveAssets();
                        }
                    }
                    GUI.enabled = true;
                    GUILayout.Space(100);
                }
                GUILayout.EndHorizontal();
                DrawNote("If you are using a free domain, you may need to remove the <b>www.</b> from the URL for it to work.");
                DownArrow();
                DrawHyperlinkText("Now in the Inspector Window of the Unity Editor you should see the fields of <link=asset:Assets/Addons/ULoginSystemPro/Resources/LoginDataBasePro.asset>LoginDataBasePro</link> <i>(otherwise click the button below)</i>, if everything work correctly you should see your URL assigned in the <b>PhpHostPath</b> field.\n\n-Remember from the last step the <b>SecretKey</b> that was in <b>bl_Common.php -> SECRET_KEY</b>, if you have change it in <b>bl_Common.php</b> you have to set the same Key in the field <b>Secret Key</b> of <link=asset:Assets/Addons/ULoginSystemPro/Resources/LoginDataBasePro.asset>LoginDataBasePro</link>.");
                DrawImage(GetServerImage(11));
                if (DrawButton("LoginDataBasePro"))
                {
                    Selection.activeObject = bl_LoginProDataBase.Instance;
                    EditorGUIUtility.PingObject(bl_LoginProDataBase.Instance);
                }
            }
            else if (subStep == 2)
            {
                DrawText("Now, you need to set up the tables in your database using SQL. This can be done either manually or automatically.\n\nTo set up manually, you can use a database tool like phpMyAdmin and run the SQL query in its SQL panel, or you can execute it directly here.");
                DownArrow();
                DrawSimpleText("First let's check that the tables have not been created yet, click on the button below to check the tables.");
                GUILayout.Space(5);
                bool isLURL = bl_LoginProDataBase.Instance.PhpHostPath.ToString().Contains("lovatto");
                if (isLURL)
                {
                    DrawNote("<color=#CA2525FF>You're still using the lovatto studio URL which is for demonstration only, please use your own URL to continue.</color>");
                }
                GUI.enabled = (!isLoadingWWW && !isLURL);
                Space(10);
                using (new CenteredScope())
                {
                    if (GUILayout.Button("Verify Database Status", MFPSEditorStyles.EditorSkin.customStyles[11], GUILayout.Height(30), GUILayout.Width(200)))
                    {
                        if (spinner != null) spinner.SetActive(true);
                        isLoadingWWW = true;
                        EditorCoroutines.StartBackgroundTask(Check());
                        IEnumerator Check()
                        {
                            WWWForm wf = new();
                            wf.AddField("type", 3);

                            using (var w = UnityWebRequest.Post(bl_LoginProDataBase.GetUrl("creator"), wf))
                            {
                                checkID = 1;
                                w.SendWebRequest();

                                while (!w.isDone) yield return null;

                                isLoadingWWW = false;
                                if (spinner != null) spinner.SetActive(false);

                                int code = (int)w.responseCode;

                                if (bl_DataBaseUtils.IsNetworkError(w))
                                {
                                    checkID = 6;
                                    Debug.LogError(w.error);

                                    if (code == 404)
                                    {
                                        checkLog = "<color=#CA2525FF>Error: 404 Not Found, make sure you have uploaded the PHP scripts and that the URL you defined in LoginDataBasePro > PhpHostPath is correct.</color>";
                                    }
                                    else
                                    {
                                        checkLog = "<color=#CA2525FF>Unexpected error with the request, check the console for more information.</color>";
                                    }

                                    yield break;
                                }

                                string result = w.downloadHandler.text;
                                Debug.Log($"({code}): {result}");

                                if (code == 201)
                                {
                                    checkID = 2;
                                    checkLog = "<color=#4DAD23FF>Database tables are already created!</color>";
                                }
                                else if (code == 204)
                                {
                                    checkID = 3;
                                    checkLog = "<color=#B99429FF>Database tables are not created yet.</color>";
                                }
                                else if (code == 404)
                                {
                                    checkLog = "<color=#CA2525FF>Error: 404 Not Found, make sure you have uploaded the PHP scripts and that the URL you defined in LoginDataBasePro > PhpHostPath is correct.</color>";
                                    checkID = 6;
                                }
                                else
                                {
                                    checkID = 3;
                                    checkLog = $"<color=#B99429FF>Unexpected response: {result}</color>";
                                }
                            }
                        }
                    }
                }

                using (new CenteredScope())
                {
                    GUI.enabled = true;
                    if (checkID == 1)
                    {
                        GUILayout.Label("LOADING...", Style.TextStyle);
                    }
                    else if (checkID == 2)
                    {
                        GUILayout.Label(checkLog, Style.TextStyle);
                    }
                    else if (checkID >= 3)
                    {
                        GUI.enabled = (!isLoadingWWW);
                        GUILayout.Label("The tables have not been created yet, click on the button below to create the tables automatically.", Style.TextStyle);
                        GUILayout.Space(5);
                        if (GUILayout.Button("Setup Database", MFPSEditorStyles.EditorSkin.customStyles[11]))
                        {
                            EditorCoroutines.StartBackgroundTask(DoCreateTables());
                            checkID = 4;
                        }
                        GUI.enabled = true;
                        if (checkID == 4) { GUILayout.Label("LOADING..."); }
                        if (checkID == 5)
                        {
                            DrawText("<color=#4DAD23FF>Done!, Tables has been created successfully, continue with the next step.</color>");
                        }
                        else if (checkID == 6)
                        {
                            DrawText("<color=#BE1818FF>Couldn't create the tables in the database, check the console for more information regarding the error.</color>");
                        }
                    }

                    if (spinner != null && isLoadingWWW)
                    {

                        spinner.DrawSpinner();
                    }
                }
                Repaint();
            }
            else if (subStep == 3)
            {
                DrawText("You are all set! you have set up your database and are ready to use ULogin System!");
                DownArrow();
                DrawText("Some the options in <b>LoginDataBasePro</b>:");
                DrawHorizontalColumn("Update IP", "ULogin collect the IP of the register user in order to block their IP if they get banned in game, if you enable this ULogin will check the IP each time" +
                    " that the user log-in so always keep the store IP update");
                DrawHorizontalColumn("Detect Ban", "Basically is = to say: you wanna use Ban Features.");
                DrawHorizontalColumn("Require Email Verification", "After register a account user is required to verify his email in order to log-in?");
                DrawHorizontalColumn("Check Ban In Mid", "Check if the player has not been banned each certain amount of time, if this is false that check will only be fire when player log-in");
                DrawHorizontalColumn("Can Register Same Email", "Can an email be use to register different accounts?");
            }
        }
        else if (hostingType == HostingType.DirectAdmin)
        {
            if (subStep == 0)
            {
                DrawText("<b><size=20>Setup backend files</size></b>\n\nNow that we’ve created the hosting server and MySQL database, the next step is to <b>upload and configure the ULogin Pro Web API backend files</b>. These files include the PHP scripts that handle communication between your game client and the server database.\n\nBefore uploading the files, we need to configure the database connection details inside the `<b>bl_Common.php</b>` script. This script is located in the project folder: <i><i>Assets ➔ Addons ➔ ULoginSystemPro ➔ Content ➔ Scripts ➔ Php ➔ bl_Common.php</i></i>.\n\nYou can open the script in any text editor and manually update the database connection details. However, to make this easier, you can also use the form below to fill in your connection details—these will be applied to the script automatically.\n\nTo proceed, retrieve your <b>database connection details</b> (explained below) and either:\n \n• Fill them in using the window form, or\n\n• Manually enter them in the `<b>bl_Common.php</b>` script by replacing the placeholder values.");
                DrawText("<size=18><b>Set Up Database Connection Details</b></size>\n\nThe database\n \n• <b>MySQL Host</b>\n• <b>Username</b>\n• <b>Password</b>\n• <b>Database Name</b>\n\nNow, simply copy each of these values from the dashboard and paste it into the form below, or directly into the corresponding fields inside the `<b>bl_Common.php</b>` script.\n\nStart with the <b>MySQL Host</b>, copy it, and paste it into the appropriate field. Then repeat this process for the <b>Username</b>, <b>Password</b>, and <b>Database Name</b>.");
                DrawServerImage("img-32.png");
                DrawHorizontalSeparator();

                mysqlHost = EditorGUILayout.TextField("MySQL Hostname", mysqlHost);
                mysqlUser = EditorGUILayout.TextField("MySQL Username", mysqlUser);
                mysqlPass = EditorGUILayout.PasswordField("MySQL Password", mysqlPass);
                mysqlDB = EditorGUILayout.TextField("MySQL Database name", mysqlDB);
                GUILayout.Space(10);
                if (GUILayout.Button("Apply to bl_Common.php", MFPSEditorStyles.EditorSkin.customStyles[11], GUILayout.Height(30), GUILayout.Width(200)))
                {
                    if (string.IsNullOrEmpty(mysqlHost) || string.IsNullOrEmpty(mysqlUser) || string.IsNullOrEmpty(mysqlPass) || string.IsNullOrEmpty(mysqlDB))
                    {
                        Debug.LogError("Please fill in all the fields to continue.");
                        return;
                    }
                    string filePath = Path.Combine(Application.dataPath, "Addons/ULoginSystemPro/Content/Scripts/Php/bl_Common.php");
                    string fileContent = File.ReadAllText(filePath);
                    fileContent = fileContent.Replace("HOST_NAME_HERE", mysqlHost);
                    fileContent = fileContent.Replace("DATABASE_USERNAME_HERE", mysqlUser);
                    fileContent = fileContent.Replace("DATABASE_PASSWORD_HERE", mysqlPass);
                    fileContent = fileContent.Replace("DATABASE_NAME_HERE", mysqlDB);
                    string secretKey = bl_DataBaseUtils.GenerateStrongKey();
                    fileContent = fileContent.Replace("123456", secretKey);
                    string p2pEncryption = bl_LoginProDataBase.Instance.PeerToPeerEncryption ? "true" : "false";
                    fileContent = fileContent.Replace("PER_TO_PER_ENCRYPTION = false;", $"PER_TO_PER_ENCRYPTION = {p2pEncryption};");
                    bl_LoginProDataBase.Instance.SecretKey = secretKey;
                    EditorUtility.SetDirty(bl_LoginProDataBase.Instance);
                    AssetDatabase.SaveAssets();
                    File.WriteAllText(filePath, fileContent);
                    AssetDatabase.Refresh();
                    NextStep();
                }
            }
            else if (subStep == 1)
            {
                DrawText("Now the next step is upload the server side scripts (.php, .sql and .xml) to your hosting space directory.\n\nLets explain first in what consist a directory first, very short, let say your registered domain is <color=#79D3FFFF>myexampledomain.com</color>, that is the root of your domain address/URL, now you can create subfolders in that domain to extend the address, so if you create a folder called <i>phpfiles</i> then the address to point to that folder will be <color=#79D3FFFF>myexampldomain.com/phpfiles/</color> if you create another folder inside this you simple add the folder name plus a right-slash at the end.");

                DrawHyperlinkText("Now to manage your folders/domain directory and upload files to it you need an FTP Client, since some web hosting file uploaders don't support nested folders uploads we have to use <b>FileZilla FTP Client</b> to upload our files to our server, FileZilla is free software, you can download it here: <link=https://filezilla-project.org/>https://filezilla-project.org/</link> or use your preferred FTP Client program.\n\n<b>Download the FTP Client</b> not the FTP Server.\n\nOnce you download it -> install it following the installation wizard of the program -> then <b>Open</b> it.\n\nNow to be able to upload the files using this tools you need to set your FTP Credentials, all web hostings provide these credentials in their panel/dashboard, in DirectAdmin you can find or create these credentials in the<b>FTP Management</b> option");
                DrawServerImage("img-33.png");
                DownArrow();
                DrawText("After clicking it you will be redirected to a page where you should see the button <b>CREATE FTP ACCOUNT</b> > click it > in the new page set a username and a password and respective fields then click on the <b>CREATE</b> button.");
                DrawServerImage("img-34.png");
                DownArrow();
                DrawText("If the FTP account gets created a popup should be prompt with your account username and password.\n \nNow open FileZilla and at the top of the menu you will see the fields to insert your FTP credentials, in the <b>Username</b> and <b>Password</b> fields set the values from your just created FTP account, and in the <b>Host</b> field paste your account username again <b>but remove the account name and the '@'</b> so just keep the domain name, <b>e.g</b> <i>if the username is ftpdev@wh1010101.ispot.cc just leave wh1010101.ispot.cc</i>, then in the <b>Port</b> field set <b>21</b>, then Click on the <b>Quickconnect</b> button.\n\nIf the credentials are correct you should see a message like <i><b>Directory listing of \"/\" successful</b></i>, if that's so then you are ready to upload the files.");
                DrawServerImage("img-35.png");
                DownArrow();
                DrawText("Now on the FileZilla in the <b>Remote Site</b> window area you should see the root directory of your domain with some sub-folders, in this and most hostings setups <b>all online files must be uploaded inside the `<b>public_html</b>` folder</b>, so double-click that folder in FileZilla to open it.\n\nWith the `<b>public_html</b>` directory open, it’s time to upload the <b>ULogin Pro server files</b>. To make this easier, click the button below—this will automatically prepare and select a clean folder structure for you to upload.");

                Space(10);
                using (new CenteredScope())
                {
                    if (GUILayout.Button("Select folder to upload", MFPSEditorStyles.EditorSkin.customStyles[11], GUILayout.Height(30), GUILayout.Width(200)))
                    {
                        string projectPath = Application.dataPath;
                        projectPath = projectPath.Replace("Assets", "");
                        projectPath = Path.Combine(projectPath, "Temp/ULoginProServerFiles/php");

                        try
                        {
                            string sourcePath = Path.Combine(Application.dataPath, "Addons/ULoginSystemPro/Content/Scripts/Php");
                            CopyFolder(sourcePath, projectPath);
                            // delete the .meta files
                            string[] metaFiles = Directory.GetFiles(projectPath, "*.meta", SearchOption.AllDirectories);
                            foreach (string metaFile in metaFiles)
                            {
                                File.Delete(metaFile);
                            }

                            ShowInFileBrowser(projectPath);

                        }
                        catch (Exception e)
                        {
                            Debug.LogError($"Error preparing files: {e.Message}");
                        }
                    }
                }
                DrawText("After clicking the button, a file browser window will open showing a folder named <b>`<b>php</b>`</b>. This is the folder you need to upload.\n\nSimply drag the `<b>php</b>` folder into the <b>Remote Site</b> panel in FileZilla <i>(inside the public_html directory)</i>, and wait for all the files to finish uploading.");
                DrawServerImage("img-46.png");
                DrawText("Once all scripts are uploaded, copy the URL from the <b>Remote Site</b> directory field <i>(on FileZilla)</i>");
                DrawServerImage(20);
                DrawText("This is just the directory to your files folder container, paste it in the <b>Directory</b> field below, then add your domain name in the <b>Domain</b> field.\n \nIf you don't know which is your domain name, in the DirectAdmin panel select the <b>Domain Setup</b> option:");
                DrawServerImage("img-36.png");
                DrawText("On the new page, you should see two or more domains in the list, one is the domain you specified when purchased the hosting plan, this is the domain you should <b>ONLY use it if you purchased the domain name</b>, keep in mind that the domain is not included in the same payment of the hosting plan, so if you didn't pay for the domain separately, you have to use the free domain included with your plan, which should be the second domain in the list.");
                DrawServerImage("img-37.png");
                DrawNote("If you decide that you want to acquire the paid domain, which is actually required if you want to install the SSL certificate for HTTPS, you can do it any time from the InterServer hosting plan dashboard, there you will see an option to purchase the domain.");
                DrawText("Copy your domain and then paste it below in the <b>Domain</b> field, then click on the <b>Format</b> button to generate the correct URL.");
                Space(10);
                EditorGUILayout.BeginVertical("box");
                if (string.IsNullOrEmpty(formatedURL))
                {
                    GUILayout.Label("Directory <i>e.g: /public_html/mygame/php</i>", Style.TextStyle);
                    unformatedURL = EditorGUILayout.TextField(unformatedURL);
                    Space(18);
                    GUILayout.Label("Domain <i>e.g: mydomain.com or wh1082556.ispot.cc</i>", Style.TextStyle);
                    domainStr = EditorGUILayout.TextField(domainStr);

                    GUI.enabled = !string.IsNullOrEmpty(unformatedURL) && !string.IsNullOrEmpty(domainStr);
                    if (GUILayout.Button("Format", EditorStyles.toolbarButton, GUILayout.Width(100)))
                    {
                        string url = domainStr;
                        if (url.StartsWith("/"))
                        {
                            url = url.Remove(0, 1);
                            url = $"http://www.{url}";
                        }
                        else if (!url.StartsWith("http"))
                        {
                            url = $"http://www.{url}";
                        }

                        string dir = unformatedURL;
                        if (dir.StartsWith("/"))
                        {
                            dir = dir.Remove(0, 1);
                        }
                        if (dir.Contains("public_html/"))
                        {
                            dir = dir.Replace("public_html/", "");
                        }

                        if (!url.EndsWith("/"))
                        {
                            url += "/";
                        }

                        url = $"{url}{dir}";

                        if (!url.EndsWith("/"))
                        {
                            url += "/";
                        }

                        formatedURL = url;
                        GUI.FocusControl(null);
                        Repaint();
                    }
                }
                else
                {
                    GUILayout.Label(EditorGUIUtility.IconContent("Collab").image, GUILayout.Width(20));
                    formatedURL = EditorGUILayout.TextField(formatedURL);
                    GUI.enabled = !string.IsNullOrEmpty(formatedURL);
                    if (GUILayout.Button("Assign URL", EditorStyles.toolbarButton, GUILayout.Width(100)))
                    {
                        bl_LoginProDataBase.Instance.PhpHostPath = formatedURL;
                        EditorUtility.SetDirty(bl_LoginProDataBase.Instance);
                        Selection.activeObject = bl_LoginProDataBase.Instance;
                        EditorGUIUtility.PingObject(bl_LoginProDataBase.Instance);

                        PlayerSettings.insecureHttpOption = InsecureHttpOption.AlwaysAllowed;
                        AssetDatabase.SaveAssets();
                    }
                }
                GUI.enabled = true;
                EditorGUILayout.EndVertical();
                DrawNote("If you are using a free domain, you may need to remove the <b>www.</b> from the URL for it to work.");
                DownArrow();
                DrawHyperlinkText("Now in the Inspector Window of the Unity Editor you should see the fields of <link=asset:Assets/Addons/ULoginSystemPro/Resources/LoginDataBasePro.asset>LoginDataBasePro</link>, if everything work correctly you should see your URL assigned in the <b>PhpHostPath</b> field.");
                DrawServerImage(11);
            }
            else if (subStep == 2)
            {
                DrawText("Now, you need to set up the tables in your database using SQL. This can be done either manually or automatically.\n\nTo set up manually, you can use a database tool like phpMyAdmin and run the SQL query in its SQL panel, or you can execute it directly here.");
                DownArrow();
                DrawText("First let's check that the tables have not been created yet, click on the button below to check the tables.");
                GUILayout.Space(5);
                bool isLURL = bl_LoginProDataBase.Instance.PhpHostPath.ToString().Contains("lovatto");
                if (isLURL)
                {
                    DrawNote("<color=#CA2525FF>You're still using the lovatto studio URL which is for demonstration only, please use your own URL to continue.</color>");
                }
                GUI.enabled = (!isLoadingWWW && !isLURL);
                Space(10);
                using (new CenteredScope())
                {
                    if (GUILayout.Button("Verify Database Status", MFPSEditorStyles.EditorSkin.customStyles[11], GUILayout.Height(30), GUILayout.Width(200)))
                    {
                        if (spinner != null) spinner.SetActive(true);
                        isLoadingWWW = true;
                        EditorCoroutines.StartBackgroundTask(Check());
                        IEnumerator Check()
                        {
                            WWWForm wf = new();
                            wf.AddField("type", 3);

                            using (var w = UnityWebRequest.Post(bl_LoginProDataBase.GetUrl("creator"), wf))
                            {
                                checkID = 1;
                                w.SendWebRequest();

                                while (!w.isDone) yield return null;

                                isLoadingWWW = false;
                                if (spinner != null) spinner.SetActive(false);

                                int code = (int)w.responseCode;

                                if (bl_DataBaseUtils.IsNetworkError(w))
                                {
                                    checkID = 6;
                                    Debug.LogError(w.error);

                                    if (code == 404)
                                    {
                                        checkLog = "<color=#CA2525FF>Error: 404 Not Found, make sure you have uploaded the PHP scripts and that the URL you defined in LoginDataBasePro > PhpHostPath is correct.</color>";
                                    }
                                    else
                                    {
                                        checkLog = "<color=#CA2525FF>Unexpected error with the request, check the console for more information.</color>";
                                    }

                                    yield break;
                                }

                                string result = w.downloadHandler.text;
                                Debug.Log($"({code}): {result}");

                                if (code == 201)
                                {
                                    checkID = 2;
                                    checkLog = "<color=#4DAD23FF>Database tables are already created!</color>";
                                }
                                else if (code == 204)
                                {
                                    checkID = 3;
                                    checkLog = "<color=#B99429FF>Database tables are not created yet.</color>";
                                }
                                else if (code == 404)
                                {
                                    checkLog = "<color=#CA2525FF>Error: 404 Not Found, make sure you have uploaded the PHP scripts and that the URL you defined in LoginDataBasePro > PhpHostPath is correct.</color>";
                                    checkID = 6;
                                }
                                else
                                {
                                    checkID = 3;
                                    checkLog = $"<color=#B99429FF>Unexpected response: {result}</color>";
                                }
                            }
                        }
                    }
                }

                using (new CenteredScope())
                {
                    GUI.enabled = true;
                    if (checkID == 1)
                    {
                        GUILayout.Label("LOADING...", Style.TextStyle);
                    }
                    else if (checkID == 2)
                    {
                        GUILayout.Label(checkLog, Style.TextStyle);
                    }
                    else if (checkID >= 3)
                    {
                        GUI.enabled = (!isLoadingWWW);
                        GUILayout.Label("The tables have not been created yet, click on the button below to create the tables automatically.", Style.TextStyle);
                        GUILayout.Space(5);
                        if (GUILayout.Button("Setup Database", MFPSEditorStyles.EditorSkin.customStyles[11]))
                        {
                            EditorCoroutines.StartBackgroundTask(DoCreateTables());
                            checkID = 4;
                        }
                        GUI.enabled = true;
                        if (checkID == 4) { GUILayout.Label("LOADING..."); }
                        if (checkID == 5)
                        {
                            DrawText("<color=#4DAD23FF>Done!, Tables has been created successfully, continue with the next step.</color>");
                        }
                        else if (checkID == 6)
                        {
                            DrawText("<color=#BE1818FF>Couldn't create the tables in the database, check the console for more information regarding the error.</color>");
                        }
                    }

                    if (spinner != null && isLoadingWWW)
                    {

                        spinner.DrawSpinner();
                    }
                }
                Repaint();
            }
            else if (subStep == 3)
            {
                DrawText("You are all set! you have set up your database and are ready to use ULogin System!");
                DownArrow();
                DrawText("So let me explain some the options in <b>LoginDataBasePro</b>");
                DrawHorizontalColumn("Update IP", "ULogin collect the IP of the register user in order to block their IP if they get banned in game, if you enable this ULogin will check the IP each time" +
                    " that the user log-in so always keep the store IP update");
                DrawHorizontalColumn("Detect Ban", "Basically is = to say: you wanna use Ban Features.");
                DrawHorizontalColumn("Require Email Verification", "After register a account user is required to verify his email in order to log-in?");
                DrawHorizontalColumn("Check Ban In Mid", "Check if the player has not been banned each certain amount of time, if this is false that check will only be fire when player log-in");
                DrawHorizontalColumn("Can Register Same Email", "Can an email be use to register different accounts?");
            }
        }
        else if (hostingType == HostingType.InfinityFree)
        {
            DrawULoginSetupInfinityFree();
        }
    }

    private void DrawULoginSetupInfinityFree()
    {
        if (subStep == 0)
        {
            DrawText("<b><size=20>Setup backend files</size></b>\n\nNow that we’ve created the hosting server and MySQL database, the next step is to <b>upload and configure the ULogin Pro Web API backend files</b>. These files include the PHP scripts that handle communication between your game client and the server database.\n\nBefore uploading the files, we need to configure the database connection details inside the `<b>bl_Common.php</b>` script. This script is located in the project folder: <i><i>Assets ➔ Addons ➔ ULoginSystemPro ➔ Content ➔ Scripts ➔ Php ➔ bl_Common.php</i></i>.\n\nYou can open the script in any text editor and manually update the database connection details. However, to make this easier, you can also use the form below to fill in your connection details—these will be applied to the script automatically.\n\nTo proceed, retrieve your <b>database connection details</b> (explained below) and either:\n \n• Fill them in using the window form, or\n\n• Manually enter them in the `<b>bl_Common.php</b>` script by replacing the placeholder values.");
            DrawText("<size=18><b>Set Up Database Connection Details</b></size>\n\nTo get your database connection details, go back to your <b>InfinityFree account dashboard</b>. In the <b>MySQL Databases</b> section, you'll find a box labeled <b>MySQL Connection Details</b>. This contains all the information you need:\n \n• <b>MySQL Host</b>\n• <b>Username</b>\n• <b>Password</b>\n• <b>Database Name</b>\n\nNow, simply copy each value from the dashboard and paste it into the form below, or directly into the corresponding fields inside the `<b>bl_Common.php</b>` script.\n\nStart with the <b>MySQL Host</b>, copy it, and paste it into the appropriate field. Then repeat this process for the <b>Username</b>, <b>Password</b>, and <b>Database Name</b>.");
            DrawServerImage("img-44.png");
            DrawNote("<b>Important:</b> When copying the <b>MySQL Database Name</b>, make sure you get it from the <b>\"List of MySQL Databases\"</b> section—not from the placeholder shown in the <b>\"MySQL Connection Details\"</b> box (e.g., `<b>if0_12345678_XXX</b>`). The placeholder is just an example and not your actual database name.");
            DrawHorizontalSeparator();

            mysqlHost = EditorGUILayout.TextField("MySQL Hostname", mysqlHost);
            mysqlUser = EditorGUILayout.TextField("MySQL Username", mysqlUser);
            mysqlPass = EditorGUILayout.PasswordField("MySQL Password", mysqlPass);
            mysqlDB = EditorGUILayout.TextField("MySQL Database name", mysqlDB);
            GUILayout.Space(10);
            if (GUILayout.Button("Apply to bl_Common.php", MFPSEditorStyles.EditorSkin.customStyles[11], GUILayout.Height(30), GUILayout.Width(200)))
            {
                if (string.IsNullOrEmpty(mysqlHost) || string.IsNullOrEmpty(mysqlUser) || string.IsNullOrEmpty(mysqlPass) || string.IsNullOrEmpty(mysqlDB))
                {
                    Debug.LogError("Please fill in all the fields to continue.");
                    return;
                }
                string filePath = Path.Combine(Application.dataPath, "Addons/ULoginSystemPro/Content/Scripts/Php/bl_Common.php");
                string fileContent = File.ReadAllText(filePath);
                fileContent = fileContent.Replace("HOST_NAME_HERE", mysqlHost);
                fileContent = fileContent.Replace("DATABASE_USERNAME_HERE", mysqlUser);
                fileContent = fileContent.Replace("DATABASE_PASSWORD_HERE", mysqlPass);
                fileContent = fileContent.Replace("DATABASE_NAME_HERE", mysqlDB);
                string secretKey = bl_DataBaseUtils.GenerateStrongKey();
                fileContent = fileContent.Replace("123456", secretKey);
                string p2pEncryption = bl_LoginProDataBase.Instance.PeerToPeerEncryption ? "true" : "false";
                fileContent = fileContent.Replace("PER_TO_PER_ENCRYPTION = false;", $"PER_TO_PER_ENCRYPTION = {p2pEncryption};");
                bl_LoginProDataBase.Instance.SecretKey = secretKey;
                EditorUtility.SetDirty(bl_LoginProDataBase.Instance);
                AssetDatabase.SaveAssets();
                File.WriteAllText(filePath, fileContent);
                AssetDatabase.Refresh();
                NextStep();
            }
        }
        else if (subStep == 1)
        {
            DrawSuperText("Now that the database connection details are set up, it’s time to <b>upload the ULogin Pro backend files to your hosting server</b>. To do this, we’ll use <b>FTP (File Transfer Protocol)</b> with a free tool called <b>FileZilla</b>.\n \n<b>Download FileZilla FTP Client here:</b> <i><?link=https://filezilla-project.org/>https://filezilla-project.org/</link></i>\nMake sure you download the <b>Client</b>, not the <b>Server</b> version.\n\nOnce the installer is downloaded, run it and follow the steps to complete the installation. After that, open FileZilla to proceed.");
            DrawText("<size=18><b>Upload Files</b></size>\n\nTo upload the files, we first need to <b>establish an FTP connection</b> with the hosting server using FileZilla.\n\n1. Open your <b>InfinityFree dashboard</b> and navigate to the <b>FTP Details</b> section in the left-hand menu.\n2. In this section, you’ll find the necessary connection info:\n\n <b>FTP Hostname</b>\n <b>FTP Username</b>\n <b>FTP Password</b>\n\nCopy each of these values and paste them into the corresponding fields in <b>FileZilla</b> <i>(at the top of the window).</i>");
            DrawServerImage("img-45.png");
            DrawText("Once all the fields are filled in, click <b>Quickconnect</b> to establish the FTP connection.\n\nIf the credentials are correct, you should see the server’s file listing appear in FileZilla—typically showing folders like `<b>htdocs</b>`, `<b>.htaccess</b>`, `<b>.override</b>`, and others.\n\nOn InfinityFree, <b>all website files must be uploaded inside the `<b>htdocs</b>` folder</b>, so double-click that folder in FileZilla to open it.\n\nWith the `<b>htdocs</b>` directory open, it’s time to upload the <b>ULogin Pro server files</b>. To make this easier, click the button below—this will automatically prepare and select a clean folder structure for you to upload.");

            Space(10);
            using (new CenteredScope())
            {
                if (GUILayout.Button("Select folder to upload", MFPSEditorStyles.EditorSkin.customStyles[11], GUILayout.Height(30), GUILayout.Width(200)))
                {
                    string projectPath = Application.dataPath;
                    projectPath = projectPath.Replace("Assets", "");
                    projectPath = Path.Combine(projectPath, "Temp/ULoginProServerFiles/php");

                    try
                    {
                        string sourcePath = Path.Combine(Application.dataPath, "Addons/ULoginSystemPro/Content/Scripts/Php");
                        CopyFolder(sourcePath, projectPath);
                        // delete the .meta files
                        string[] metaFiles = Directory.GetFiles(projectPath, "*.meta", SearchOption.AllDirectories);
                        foreach (string metaFile in metaFiles)
                        {
                            File.Delete(metaFile);
                        }

                        ShowInFileBrowser(projectPath);

                    }
                    catch (Exception e)
                    {
                        Debug.LogError($"Error preparing files: {e.Message}");
                    }
                }
            }
            DrawText("After clicking the button, a file browser window will open showing a folder named <b>`<b>php</b>`</b>. This is the folder you need to upload.\n\nSimply drag the `<b>php</b>` folder into the <b>Remote Site</b> panel in FileZilla <i>(inside the `<b>htdocs</b>` directory)</i>, and wait for all the files to finish uploading.");
            DrawServerImage("img-46.png");
            DrawText("Once the upload is complete, continue with the next step.");
        }
        else if (subStep == 2)
        {
            DrawText("Now we need to get the <b>absolute URL to the ULogin Pro Web API</b>, which is simply a combination of your <b>domain name</b> and the directory where the `<b>php</b>` folder was uploaded.\n \n\nIf you followed this tutorial exactly, the folder is located at `<b>php/</b>`, so your API URL will look like this:\n`<b>https://yourdomain.com/php/</b>`\n \n\nYour domain name is the one you chose when setting up your InfinityFree hosting account. If you don’t remember it:\n \n1. Go to the <b>Home</b> tab in your InfinityFree account dashboard.\n\n2. Look for the <b>Domains</b> box—you’ll see the domain name you created there.\nFor example: `<b>mfps.infinityfreeapp.com</b>`");
            DrawServerImage("img-47.png");
            DrawText("Copy the domain name and paste it into the <b>Domain Name</b> field below. Then click the <b>Apply</b> button to set it.");
            Space(10);
            EditorGUILayout.BeginHorizontal();
            Space(10);
            domainStr = EditorGUILayout.TextField("Domain Name", domainStr);
            GUI.enabled = !string.IsNullOrEmpty(domainStr);
            if (GUILayout.Button("Apply", MFPSEditorStyles.EditorSkin.customStyles[11], GUILayout.Height(30), GUILayout.Width(100)))
            {
                domainStr = domainStr.Trim();
                formatedURL = $"http://{domainStr}/php/";
                bl_LoginProDataBase.Instance.PhpHostPath = formatedURL;
                EditorUtility.SetDirty(bl_LoginProDataBase.Instance);
                Selection.activeObject = bl_LoginProDataBase.Instance;
                EditorGUIUtility.PingObject(bl_LoginProDataBase.Instance);

                PlayerSettings.insecureHttpOption = InsecureHttpOption.AlwaysAllowed;
                AssetDatabase.SaveAssets();

                NextStep();
            }
            GUI.enabled = true;
            Space(10);
            EditorGUILayout.EndHorizontal();
        }
        else if (subStep == 3)
        {
            DrawText("The final step is to <b>run the database table creation command</b>. If all previous steps were completed correctly, clicking the button below will automatically create the necessary tables the server database.\n\nIf the operation is successful, you’ll see a confirmation message in the console window—and that’s it, ULogin Pro is ready to use.\n\nIf something goes wrong, you’ll see a warning or error message with details about the issue. In that case, refer to the <b>Diagnostics</b> section of this tutorial for help with common installation problems.");
            Space(10);
            using (new CenteredScope())
            {
                if (GUILayout.Button("Create Tables", MFPSEditorStyles.EditorSkin.customStyles[11], GUILayout.Height(30), GUILayout.Width(200)))
                {
                    CreateTables();
                }
            }
            GUILayout.Label(checkLog, Style.TextStyle);
            if (spinner != null && spinner.IsActive) spinner?.DrawSpinner();
        }
    }

    private void CreateTables()
    {
        if (isLoadingWWW) return;

        isLoadingWWW = true;
        checkLog = string.Empty;
        spinner?.SetActive(true);

        EditorCoroutines.StartBackgroundTask(Check());
        IEnumerator Check()
        {
            WWWForm wf = new();
            wf.AddField("type", 3);

            using (var w = UnityWebRequest.Post(bl_LoginProDataBase.GetUrl("init"), wf))
            {
                w.SetRequestHeader("User-Agent", "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 Chrome/122 Safari/537.36");
                w.SendWebRequest();
                while (!w.isDone) yield return null;

                int code = (int)w.responseCode;

                if (bl_DataBaseUtils.IsNetworkError(w))
                {
                    Debug.LogError($"Unexpected response, Code: {code}, Error: {w.error}");
                    isLoadingWWW = false;
                    spinner?.SetActive(false);

                    if (code == 404)
                    {
                        checkLog = "<color=#CA2525FF>Error: 404 Not Found, make sure you have uploaded the PHP scripts and that the URL you defined in LoginDataBasePro > PhpHostPath is correct.</color>";
                    }
                    else
                    {
                        checkLog = "<color=#CA2525FF>Unexpected error with the request, check the console for more information.</color>";
                    }
                    yield break;
                }

                string result = w.downloadHandler.text;

                if (code == 204)
                {
                    // database have not been created yet
                    EditorCoroutines.StartBackgroundTask(DoCreateTables());
                }
                else
                {
                    if (code == 201)
                    {
                        checkLog = "<color=#4DAD23FF>Database tables are already created!</color>";
                    }
                    else if (code == 404)
                    {
                        checkLog = "<color=#CA2525FF>Error: 404 Not Found, make sure you have uploaded the PHP scripts and that the URL you defined in LoginDataBasePro > PhpHostPath is correct.</color>";
                    }
                    else
                    {
                        checkLog = $"<color=#B99429FF>Unexpected response: {result}</color>";
                    }
                    Debug.LogWarning($"Unexpected response, Code: {code}, Response: {result}, Error: {w.error}");
                    spinner?.SetActive(false);
                    isLoadingWWW = false;
                }
            }
        }
    }

    IEnumerator DoCreateTables()
    {
        WWWForm wf = new();
        wf.AddField("type", 7);
        wf.AddField("dbname", "sql-tables.sql");

        var url = bl_LoginProDataBase.GetUrl("creator");
        isLoadingWWW = true;
        if (spinner != null) spinner.SetActive(true);

        using (UnityWebRequest w = UnityWebRequest.Post(url, wf))
        {
            w.SendWebRequest();
            while (!w.isDone) { yield return null; }

            isLoadingWWW = false;
            if (spinner != null) spinner.SetActive(false);

            if (!bl_DataBaseUtils.IsNetworkError(w))
            {
                var text = w.downloadHandler.text;
                if (w.responseCode == 202)
                {
                    checkLog = "Tables created successfully";
                    checkID = 5;
                }
                else if (w.responseCode == 204)
                {
                    checkLog = $"The require file was not found in the server, make sure you already uploaded the ULogin Pro files in the correct server directory.";
                    checkID = 6;
                }
                else
                {
                    checkLog = text;
                    checkID = 6;
                    Debug.LogWarning($"Unexpected response, Code: {w.responseCode}, Response: {text}, Error: {w.error}");
                }
                Repaint();
            }
            else
            {
                if (w.error.Contains("destination host"))
                {
                    Debug.LogError($"{w.error}\nTry removing the www. from the URL in LoginDataBasePro->PhpHostPath");
                }
                else
                {
                    Debug.LogError($"{w.error}\n{url} - {w.responseCode}");
                }
                checkID = 6;
            }
        }
    }

    void DrawAdminPanel()
    {
        if (subStep == 0)
        {
            DrawText("ULogin Pro comes with an Admin Panel with which you can perform some user management operations like<b> ban users, resets stats, change user roles</b>, etc... and see some useful information regarding the game data stored in the database.\n \n<b>The Admin Panel comes as a Unity scene</b>, which you can include in the game build or open directly in the Unity Editor,\nthe Admin Panel scene is located at: <i>Assets ➔ Addons ➔ ULoginSystemPro ➔ Content ➔ Scenes ➔ <b>AdminPanel</b></i>\n \nWhen the scene is included in the game build, the scene is only accessible for registered users with the rank/role of Admin and Moderators, when one of these users successfully login, they'll be able to see the button to redirect to the Admin Panel scene.\n \nIn order to set the role to a player account, you have to use this Admin Panel, so<b>for the first account</b> (yours or the game admin), you have to open the scene in the Editor and set the Admin role.\n \nFor the basic operations check the next section 'Player Operations'");
        }
        else if (subStep == 1)
        {
            DrawSuperText("With an Admin Panel with which you can perform some user management operations like ban users, resets stats, change user roles, etc... and see some useful information regarding the game data stored in the database.\n \nSimply open the Admin Panel scene and then you can:\n \n<?background=#CCCCCCFF>SEARCH A PLAYER</background>\n \nIn the left menu select <b>Users</b> ➔ in the top input field set the nickname of the player that you want to ban and click on the <b>Search User</b> button ➔ If the player is found in the database you will see the information of that player account, otherwise a message in the console will inform you that it couldn't be found.\n \nWhen you found the wanted player, you can perform the following operations:");
            Space(20);
            DrawSuperText("<?background=#CCCCCCFF>BAN PLAYER</background>\n \nNext to the found player information you will see some <b>Actions</b> buttons, in order to ban that player simply click on the <b>BAN</b> button ➔ a window will appear where you have to write a <b>Reason</b> of why you are banning that player, that message will be displayed to the player next time that he tries to log in, Finally click on the <b>Ban</b> button.\n \nOnce a player is banned, you can unban him by again searching the player account ➔ in the Actions section click on the <b>UNBAN</b> button.");
            Space(20);
            DrawSuperText("<?background=#CCCCCCFF>CHANGE PLAYER ROLE</background>\n \nThe player's roles identify accounts that allow to grant or deny certain features in-game, <b>Admin and Moderator</b> roles allow the account to access the Admin Panel and the player name will be highlighted with a distinctive color in-game, the ban role, of course, means that the player is banned therefore can't access to the game anymore.\n \nIn order to change a player account role, simply search the user account, and in the player information next to the current account role you will see a few buttons representing each role ➔ click the button with the name of the role that you want to assign to that account, confirm the operation, and that's.");
            Space(20);
            DrawSuperText("<?background=#CCCCCCFF>RESET PLAYER STATS</background>\n \nIn order to reset a player account stats <i>(Kills, Deaths, and Score)</i>, simply search the player account ➔ in the Actions section click on the <b>RESET STATS</b> button.\n \n<?background=#CCCCCCFF>ALTER PLAYER COINS</background>\n \nIf you want to give or deduct coins to a player account simply search the player account ➔ in the account information next to the current account coins field you will see a button Edit, click on it ➔ on the window that will prompt set the number of coins in the input field and next to it, in the dropdown select the virtual coin to applied, and finally click on the button that represents the type of operation that you want to perform <b>(Add or Deduct)</b>.");
        }
        else if (subStep == 2)
        {
            DrawSuperText("<?background=#CCCCCCFF>DIAGNOSTIC</background>\n \nThis window in the Admin Panel allows you to perform a quick diagnostic of the game database and server reachability.\n \nJust open the window and the data will be automatically fetched, if there's something wrong you will see the value highlighted in a reddish color.");
        }
    }

    void DrawVersionChecking()
    {
        DrawText("ULogin 1.6 comes with a new featured which is 'Version Checking' what this do is compare the local game version with the server game version, if the local version is different then " +
        "players won't be able to login or play the game until they update the game.");
        DownArrow();
        DrawText("To enable this feature, simple go to <i>Assets > Addons > ULoginSystemPro > Content > Resources > LoginDataBasePro > check 'Check Game Version'</i>");
        DownArrow();
        DrawText("Now to change the Game Version, first the Local Game Version is in the GameData in the Resources folder of MFPS > GameData -> GameVersion.");
        DrawText("To change the server Game Version you need to edit the bl_Common.php script in your server and edit the variable '$GameVersion'");
    }

    void AccountRoleDoc()
    {
        DrawSuperText("In ULogin Pro you can assign custom roles to the player accounts to identify <i>\"special\"</i> accounts or simply to highlight some accounts, e.g Admin/Moderator accounts or VIP users.\n\nThese roles can be easily edited in the inspector window of <?link=asset:Assets/Addons/ULoginSystemPro/Resources/LoginDataBasePro.asset>LoginDataBasePro</link> > <b>Roles</b> list, there you can add,remove or edit any role.\n\n<b><size=16>Assign role to an account</size></b>\n\n- To assign a role to an user account you need either an admin/moderator account to open the AdminPanel scene in the editor <i>(if you are in the editor, you can simply open the AdminPanel scene manually in the editor)</i>.\n\n- Once in the AdminPanel scene, go to the <b>User</b> tab > search the user account for which you want to assign the role > once found > click in the respective role button that will appear to assign that role to that account.");
    }

    void SSLCertificateDoc()
    {
        DrawText("<b><size=16>SSL Certificate (for HTTPS)</size></b>\n\nAn SSL <i>(Secure Sockets Layer)</i> certificate, now more commonly referred to as TLS <i>(Transport Layer Security)</i>, is a digital certificate that both authenticates the identity of a web domain and enables an encrypted connection. This security protocol establishes a secure channel between a web server (where your game or service is hosted) and a web client (such as a browser used by your players) to ensure that all data transmitted between them remains private and unaltered.\n\n• <b>Purchasing SSL Certificates:</b> Many web hosting services now include SSL certificates as part of their hosting packages, often at no additional cost. If SSL isn't included, it can be purchased separately. There are also free options available, such as Let's Encrypt, which provides SSL certificates free of charge.\n\n• <b>HTTPS and Security:</b> When an SSL certificate is correctly installed on your server, your site can use HTTPS <i>(the secure version of HTTP)</i>, which encrypts all communication between the server and the client. This encryption is critical not just for enhancing security but is increasingly becoming a requirement for using third-party APIs and for meeting web standards. Major platforms like Google, Facebook, and Steam, as well as web browsers, favor HTTPS connections for their added security, often requiring them for the use of their services and for better search engine rankings.");
    }

    public string emailTo;
    void DrawEmailConfirmation()
    {
        if (hostingType == HostingType.None)
        {
            DrawWebPanelOptions();
            return;
        }

        if (hostingType == HostingType.Awardspace)
        {
            if (subStep == 0)
            {
                DrawText("ULogin Pro comes with an <b>Email confirmation</b> feature, this feature is optional and is disable by default you can enabled it in <b>LoginDataBasePro</b> -> Required Email Verification.\n\nOnce the feature is enable, when an user register/create a new account a email will send to the user email to verified that the email is real, player wont be able to log in until the email is verified.\n\nNow, this feature use SMTP <i>(Simple Mail Transport Protocol)</i> which is the protocol to send emails to servers, <b>this feature has to be enabled in your server in order to be able to send emails</b>, if you are using Awardspace SMTP is enabled by default, if you are using other hosting provider and you don't know how to check if it's enabled or how to enable it, contact the support of your hosting provider.\n\nOk, once SMTP is activated, you also need an Email account on your server that catch all your server mails, normally hosting doesn't have an default email so you have to manually created it, in Awardspace to create an Email account go to: Hosting Tools -> Emails Accounts.");
                DrawServerImage(12, TextAlignment.Center);
                DrawText("Now in the open page you will have a form to create an Email account, just fill the email name and set the password, but before created click in the \"<b>Advance Settings</b>\" and in the new settings that will appear <b>Turn On</b> the \"<b>Catch-all</b>\" and \"<b>Default e-mail for scripts</b>\" toggles, then click on <b>Create</b> button.");
                DrawServerImage(13, TextAlignment.Center);
                DrawText("Now that the email is created you have to assign it in <b>bl_Common.php</b> script <i>(the one that you upload in your server)</i> ➔ <b>ADMIN_EMAIL</b>\n\nNow your email confirmation system will be ready.");
            }
            else if (subStep == 1)
            {
                DrawSuperText("You may encounter the issue that even after setting up your server mail account, emails are not being delivered, even tho could be due to various reasons one of the most common reasons is due to the server only allows sending emails from the domain authenticated mail accounts, and in order to authenticate an email, you need to set up your SMTP account information.\n \n<?background=#FFF>1. PHPMailer library</background>\n \nIn order to set up SMTP in PHP you need an external library called PHPMailer, the required scripts are included in the ULogin Pro package from version 2.0.0++, they are located under the phpmailer folder under the Php folder, so if you didn't upload that folder when uploaded all the other ULogin Php files, you have to upload them now in the same directory in your server.\n \n<?background=#FFF>2. Set Up the SMTP Account</background>\n \nIn your server directory where all the PHP scripts are located ➔ open the script <b>bl_Common.php</b>\n \nyou will see some const variables in which you have to replace the parameter with your SMTP account information.\n \nWhere to find the SMTP information?\n \nYou can generally find your SMTP email server address in the account or settings section of your mail client, if you are not sure you can contact your hosting provider assistance to point you in the right direction.\n \nIf you are using Awardspace you can find that information in:\nHosting Tools ➔ Mail Account ➔ Select your email account in the <b>E-Mail Accounts</b> Panel ➔ Click on the right-side icon (tool icon) ➔ that will fold out some buttons ➔ click on the <b>Information</b> button ➔ this will prompt a list of tabs, under the <b>E-Mail Settings</b> you will find all the required information, copy that information <b>(Server/Host, Port, Username, and Password)</b> and paste in the bl_Mailer.php ➔ const variables respectively.\n \nAfter that simply set the variable <b>IS_SMTP</b> to <b>true</b> and save the script changes.\n \nNow the emails will be sent authenticated!");
            }
        }
        else if (hostingType == HostingType.DirectAdmin)
        {
            if (subStep == 0)
            {
                DrawText("ULogin Pro comes with an <b>Email confirmation</b> feature, this feature is optional and is disable by default you can enabled it in <b>LoginDataBasePro</b> ➔ Required Email Verification.\n \nOnce the feature is enabled, when a user register/creates a new account an email will send to the user email to verify that the email is real, the player won't be able to log in until the email is verified.\n \nNow, this feature uses SMTP <i>(Simple Mail Transport Protocol)</i> which is the protocol to send emails to servers, <b>this feature has to be enabled in your server in order to be able to send emails</b>, if you are using DirectAdmin SMTP is enabled by default, if you are using other hosting provider and you don't know how to check if it's enabled or how to enable it, contact the support of your hosting provider.\n \nOnce SMTP is activated, you also need an Email account on your server that catch all your server mails, normally hosting doesn't have a default email so you have to manually create it, in DirectAdmin to create an Email account select the E-Mail Accounts option");
                DrawServerImage("img-38.png", TextAlignment.Center);
                DrawText("On the new page, in the top right corner, you will see the button <b>CREATE ACCOUNT</b> > click it and on the new page fill the new account form then click on the <b>CREATE ACCOUNT</b> button");
                DrawServerImage("img-39.png", TextAlignment.Center);
                DrawText("If the account is created a popup window should be prompt with your account information, copy that information since you will need it if you want to active the SMTP authentication in the next step.");
                DrawServerImage("img-40.png", TextAlignment.Center);
                DrawText("Now that the email is created you have to assign it in <b>bl_Common.php</b> script <i>(the one that you upload in your server)</i> ➔ <b>ADMIN_EMAIL</b>\n\nNow your email confirmation system will be ready.");
            }
            else if (subStep == 1)
            {
                DrawSuperText("You may encounter the issue that even after setting up your server mail account, emails are not being delivered, even tho could be due to various reasons one of the most common reasons is due to the server only allows sending emails from the domain authenticated mail accounts, and in order to authenticate an email, you need to set up your SMTP account information.\n  \n<?background=#FFF>1. PHPMailer library</background>\n  \nIn order to set up SMTP in PHP you need an external library called PHPMailer, the required scripts are included in the ULogin Pro package from version 2.0.0++, they are located under the phpmailer folder under the Php folder, so if you didn't upload that folder when uploaded all the other ULogin Php files, you have to upload them now in the same directory in your server.\n  \n<?background=#FFF>2. Set Up the SMTP Account</background>\n  \nIn your server directory where all the PHP scripts are located ➔ open the script <b>bl_Common.php</b>\n  \nyou will see some const variables in which you have to replace the parameter with your SMTP account information.\n  \nWhere to find the SMTP information?\n  \nYou can generally find your SMTP email server address in the account or settings section of your mail client, if you are not sure you can contact your hosting provider assistance to point you in the right direction.\n  \nIf you are using DirectAdmin and come from the previous step, then you may have copied that information, if not, then you can find that information by selecting the E-Mail Accounts options in the DirectAdmin panel > Click on the + button on the far right side next to your email account > click on the Download... option > a file should be downloaded > open that file with a text editor.\n \nOnce you have all the required information <b>(Server/Host, Port, Username, and Password)</b> paste in the bl_Mailer.php (the one in your server) ➔ in the const variables respectively.\n  \nAfter that simply set the variable <b>IS_SMTP</b> to <b>true</b> and save the script changes.\n  \nNow the emails will be sent authenticated!");
            }
        }

        if (subStep == 2)
        {
            Space(20);
            DrawText("Use this this tool to send a test email to a email account of yours, that way you can check or debug if your email server is working and the emails are being delivered.");
            Space(20);
            GUILayout.Label("Email to send test message:", Style.TextStyle);
            emailTo = EditorGUILayout.TextField(emailTo);
            Space(10);
            using (new CenteredScope())
            {
                if (DrawButton("Send"))
                {
                    EditorCoroutines.Execute(DoSendEmail());

                    IEnumerator DoSendEmail()
                    {
                        var wf = new WWWForm();
                        // wf.AddField("sid", AnalyticsSessionInfo.sessionId.ToString());
                        wf.AddSecureField("name", "admin");
                        wf.AddSecureField("data", emailTo);
                        wf.AddSecureField("type", DBCommands.ADMIN_TEST_EMAIL);
                        wf.AddSecureField("hash", bl_DataBaseUtils.CreateSecretHash("admin"));

                        var url = bl_LoginProDataBase.GetUrl("admin");
                        using (var w = UnityWebRequest.Post(url, wf))
                        {
                            w.SendWebRequest();
                            while (!w.isDone) yield return null;

                            if (bl_UtilityHelper.IsNetworkError(w))
                            {
                                Debug.LogError($"Error: {w.error} Message: {w.downloadHandler.text}");
                            }
                            else
                            {
                                if (w.responseCode == 202)
                                {
                                    EditorUtility.DisplayDialog("Success", "Email sent successfully!", "Ok");
                                }
                                else
                                {
                                    Debug.LogWarning($"Unexpected response ({w.responseCode}): {w.downloadHandler.text} : {url}");
                                }
                            }
                        }
                    }
                }
            }
        }
    }

    void SecurityDoc()
    {
        DrawText("ULogin Pro uses many security measures in both clients and server-side to prevent common attacks/exploits to make sure that the user data is safe and also to protect the game database.\n\nJust to enums some of them:\n\n■ SQL sanitize to prevent SQL injection from the user input.\n■ Custom hash required to execute functions on server-side.\n■ P2P encryption using RSA and AES algorithms on all sensitivity requests using the latest phpseclib functions.\n■  Max login attempts.\n■ Password hashed and encrypted.\n■ Email verification.\n■ None sensitivity data is serialized in the game build.\n\nBut by default some of those features are disabled, here is a list of things that you should do to use ULogin with the maximum security measures:\n\n<size=16>1. Set a custom and secure <b>Secret Key</b>:</size>");
        DrawHyperlinkText("- You have to set this key in two places in <link=asset:Assets/Addons/ULoginSystemPro/Resources/LoginDataBasePro.asset>LoginProDataBase</link> ➔ Secret Key and in the PHP script bl_Common.php ➔ SECRET_KEY (the one that you upload to your server), it has to be the same key, make sure it is at least 16 chars long and includes letters, digits, and symbols.");
        Space(25);
        DrawHyperlinkText("<size=16>2 - Enable PeerToPeer encryption:</size>\n\n- This feature is disabled by default because it uses RSA encryption on the server-side which is a little bit slower and at a large scale requires more server resources.\n\nTo enable it simply turn on the toggle '<b>PeerToPeer Encryption</b>' in <link=asset:Assets/Addons/ULoginSystemPro/Resources/LoginDataBasePro.asset>LoginDataBasePro</link> and in <b>bl_Common.php</b> <i>(the script in your server)</i> set the const '<b>PER_TO_PER_ENCRYPTION</b>' = true.");
        DrawText("<size=16>3 - Use IL2CPP</size>\n\nWhen building your game, <b>make sure to use IL2CPP scripting backend</b> and <b>not Mono</b>, although Mono builds faster and you can use it to quickly test your builds it is old, easy to decompile and inject code in-runtime making your game vulnerable to hackers, so make sure use IL2CPP in your release builds.\n\nTo enable IL2CPP:\n\n    Go to Edit > Project Settings.\n    Click on 'Player Settings' to open the Player settings.\n    Scroll to the 'Configuration' section heading.\n    Click on the 'Scripting Backend' dropdown menu, then select '<b>IL2CPP</b>'.");
        DrawHyperlinkText("<size=16>4 - Use HTTPS</size>\n\n- This feature is external to ULogin but is a highly recommended and some times required feature that your server should have, <b>many platforms like iOS and Android required the use of secure https</b> request so if you are planning release your game on one of those platforms you must have a valid SSL certificated for your domain.\n\nTo get an SSL certificate <i>(and be able to use HTTPS instead of HTTP)</i>\nyou need to buy it, if you don't know how to install an SSL certificate on your server your best option is contact to your server hosting provider since more likely they self sell and install certificates.\n\nOnce you have a valid SSL certificated installed in your domain, you simply have to use HTTPS instead of HTTP in the URL that you set in <link=asset:Assets/Addons/ULoginSystemPro/Resources/LoginDataBasePro.asset>LoginDataBasePro</link> ➔ <b>PhpHostPath</b>, e.g: <i>http://www.mydomain.com/files/</i> ➔ should be: <i>https://www.mydomain.com/files/</i>");

        DrawSuperText("<size=16>5 - Use an obfuscator</size>\n\n- Using a tool to obfuscate the game client code can made it harder for hackers to decompile and deserialized parameters from the game, by default you can use the <?link=https://assetstore.unity.com/packages/tools/utilities/anti-cheat-toolkit-2021-202695?aid=1101lJFi>AntiCheat Toolkit</link> asset which is already integrated with ULogin Pro to obfuscate the sensitive serialized data in the heap memory and local saved data, you simply have to import it and enable it <i>(check the AntiCheat section in the MFPS documentation)</i>\n\nYou can also use an code obfuscator tool to obsfuscate the game compiled code making it harder for bad guys to reverse engineer the game code, e.g: <?link=https://assetstore.unity.com/packages/tools/utilities/obfuscator-48919?aid=1101lJFi>Obfuscator</link>");

        DrawText("<size=16>6 - Protect your bl_Common.php</size>\n\n- The <i>bl_Common.php</i> file is one of the most important, hence vulnerable files of ULogin Pro. It hosts crucial information and data about your whole ULogin Pro setup.\n\nOne simple thing you can do is to change the bl_Common.php file permission in your server to be executed and read only from the same server, for this, depending on your type of server and how you access to this file you can change the permission on different ways, normally, you can change the file permission using <b>FileZilla</b> by doing right click over the <i>bl_Common.php</i> file in the FilleZilla window > select the <b>File Permissions...</b> option > in the <b>Numeric Value</b> input field set <b>600</b> and click in the <b>Ok</b> button to save the changes.");

        DrawSuperText("<size=16>7 - Rename the PHP scripts</size>\n\n- Changing the names of some of the PHP scripts can also improve the security, you can easily rename some of the PHP scripts by simpling rename then in your server and then change then also in <?link=asset:Assets/Addons/ULoginSystemPro/Resources/LoginDataBasePro.asset>LoginDataBasePro</link> > <b>Script Names</b> fields to match them.");
    }

    public string photonAuthURL;
    void PhotonAuthDoc()
    {
        DrawText("Since version 2.1.0 ULogin Pro supports <b>Photon Authentication</b>, this feature adds an extra security layer that makes it much more difficult for players to bypass bans\n \nThe functionality is simple: when a player login and redirects to the MainMenu scene the Photon connection will first do authentication of the user to check if the IP or device ID is banned, if a ban is detected then Photon will not connect to the server making the player not able to play the game, all this happens in the server-side so even if the players are able to inject code in the client-side they won't be able to bypass this easily.\n \nThis feature is disabled by default since it requires setting up a few things in your Photon Account dashboard first.");
        DrawSuperText("<b><size=16>Setup Photon Authentication.</size></b>\n \n- To active Photon Authentication you need 3 things:\n \n1. Enable Photon Authentication in <b>LoginDataBasePro</b> > <b>Use Photon Authentication</b>.\n \n2. Have uploaded the <b>bl_Photon.php</b> to your server, which if you already set up ULogin you have already done.\n \n3. Setting up the Authentication Provider in the Photon Dashboard, for this, you have to sign in to your Photon account at: <?link=https://dashboard.photonengine.com/>https://dashboard.photonengine.com/</link>\n \nOnce you have entered your account, go to your Photon RealTime application > in the bottom of the box click on the <b>Manage</b> button");
        DrawServerImage("img-23.png");
        DrawText("In the new window scroll down to the Authentication section > click on the <b>CUSTOM SERVER</b> button.");
        DrawServerImage("img-24.png");
        DrawText("in the new window, you will paste the following URL in the <b>Authentication URL</b> field:");

        if (string.IsNullOrEmpty(photonAuthURL))
        {
            photonAuthURL = $"{bl_LoginProDataBase.Instance.PhpHostPath}bl_Photon.php";
        }
        EditorGUILayout.BeginHorizontal();
        {
            GUILayout.Space(20);
            EditorGUILayout.TextField(photonAuthURL);
            if (GUILayout.Button("Copy", GUILayout.Width(75)))
            {
                GUIUtility.systemCopyBuffer = photonAuthURL;
            }
            GUILayout.Space(20);
        }
        EditorGUILayout.EndHorizontal();
        GUILayout.Space(20);
        DrawText("Then click the button <b>ADD NEW PAIR</b> > and in the new pair fields set the Key as <b>photonKey</b> and as the value set your custom password/phrase > then click on the <b>CREATE</b> button.");
        DrawServerImage("img-25.png");
        DrawText("The last thing you have to do is set up the same password/phrase you use in bl_Photon.php > <b>PHOTON_KEY</b>, for it, open the <b>bl_Photon.php</b> script in your server and replace the default value with your custom phrase.");
        DrawServerImage("img-26.png");
        DrawText("You are all set.");
    }

    void DrawCommonProblems()
    {
        DrawSuperText("If you are receiving errors with ULogin when making an request, the first step is to check for common problems, for this you simply have to open the <?link=asset:Assets/Addons/ULoginSystemPro/Content/Scenes/AdminPanel.unity>AdminPanel</link> scene > Play > go to the <b>Diagnostic</b> tab > and check the result.\n\nIf a common problem is detected you will see a warning in the bottom of the window with the information about the problem.");
    }

    private bool diagnosticFetched = false;
    public bl_DataBaseCreator.ServerResponse diagnosticData;
    public bool diagnosticError = false;
    void DiagnosticDoc()
    {
        if (!diagnosticFetched)
        {
            FetchDiagnostic();
            diagnosticFetched = true;
        }

        if (diagnosticError)
        {
            DrawText("An error occurred while fetching the diagnostic data, please check the console for more information.");
            Space(10);
            if (DrawButton("Retry"))
            {
                diagnosticError = false;
                FetchDiagnostic();
            }
            return;
        }

        if (diagnosticData == null)
        {
            DrawText("Fetching diagnostic data...");
            return;
        }

        DrawText("The Diagnostic window in the Admin Panel allows you to perform a quick diagnostic of the game database, server reachability, and common issues with the ULogin Installation.\n\nIf there's something wrong you will see the value highlighted in a reddish color along with some information.\n\nHere is a list of the diagnostic data:");
        DrawHorizontalSeparator();

        bool isDefaultUrl = bl_LoginProDataBase.Instance.PhpHostPath.ToString().Contains("lovattocloud");

        /* if (!isDefaultUrl)
         {*/
        EditorGUILayout.BeginHorizontal();
        {
            GUILayout.FlexibleSpace();
            if (DrawButton("Refresh"))
            {
                FetchDiagnostic();
            }
            Space(10);
        }
        EditorGUILayout.EndHorizontal();
        // }

        bool positive = !isDefaultUrl;
        DrawDiagnostic("ULogin URL", positive ? "Assigned" : "Using Demo", positive ? 1 : 2, $"Still using the demo URL, you need to setup ULogin in your server and assign your own URL in {bl_LoginProDataBase.ObjectName} -> PhpHostPath");

        positive = true; // true because if we get the data that means it's reachable
        DrawDiagnostic("API Reacheable", "Yes", 1);

        positive = diagnosticData.data.ssl_support;
        DrawDiagnostic("SSL Support", positive ? "Yes" : "No", positive ? 1 : 2, "Your server supports SSL connections, this is required to use secure connections (HTTPS)");

        bool positive2 = ULoginSettings.PhpHostPath.StartsWith("https");
        string recommendation = $"SSL is highly recommended for security reasons, you can get a free SSL certificate from Let's Encrypt if you are using an paid hosting plan, SSL is required in order to use secure connections (HTTPS), if your domain have a SSL certificated then simple change the URL start from http to https in {bl_LoginProDataBase.ObjectName} -> PhpHostPath";

        if (positive) // if SSL is supported
        {
            recommendation = $"Your server supports SSL connections but you are still not using it, in {bl_LoginProDataBase.ObjectName} -> PhpHostPath > change the http to https";
        }

        DrawDiagnostic("Secure connection (HTTPS)", positive2 ? "Yes" : "No", positive2 ? 1 : 2, recommendation);

        positive = diagnosticData.data.db_reacheable;
        DrawDiagnostic("Database Reachable", positive ? "Yes" : "No", positive ? 1 : 2, "The game database is not reachable, make sure you have created it and that the credentials in the bl_Common.php in your server are correct.");

        positive = diagnosticData.data.dir_writable;
        DrawDiagnostic("Directory Writable", positive ? "Yes" : "No", positive ? 1 : 2, "The directory where the ULogin PHP scripts are located is not writable, make sure to set the permission of that directory to be writable.");

        positive = diagnosticData.data.db_info_changed;
        DrawDiagnostic("Database Connection Credentials Set", positive ? "Yes" : "No", positive ? 1 : 2, "You haven't assigned the database connection credentials in the bl_Common.php script uploaded in your server, you have to open that script and assign the mysql database connection credentials then save the changes.");

        positive = diagnosticData.data.db_table;
        DrawDiagnostic("Database Table Created", positive ? "Yes" : "No", positive ? 1 : 2, "The game database tables have not been created yet, meaning the ULogin Pro setup is not complete or something when wrong.");

        positive = diagnosticData.data.s_key_match;
        DrawDiagnostic("Secret Key Match", positive ? "Yes" : "No", positive ? 1 : 2, $"The Secret Key in the {bl_LoginProDataBase.ObjectName} > Secret Key and the one in the bl_Common.php script in your server doesn't match, make sure they are the same.");

        positive = diagnosticData.data.p2p == bl_LoginProDataBase.Instance.PeerToPeerEncryption;
        DrawDiagnostic("P2P Encryption Match", positive ? "Yes" : "No", positive ? 1 : 2, $"The Peer To Peer Encryption state doesn't match between the setting in {bl_LoginProDataBase.ObjectName} > Peer To Peer Encryption and bl_Common.php > PER_TO_PER_ENCRYPTION, both values true or false should match.");

        positive = diagnosticData.data.p2p;
        DrawDiagnostic("P2P Encryption Enabled", positive ? "Yes" : "No", positive ? 1 : 2, "The Peer To Peer Encryption is disabled, this feature adds an extra security layer that makes it much more difficult for players to bypass bans, to enable it simply turn on the toggle 'Peer To Peer Encryption' in the LoginDataBasePro and in bl_Common.php set the const 'PER_TO_PER_ENCRYPTION' = true.");

        positive = diagnosticData.data.game_version == bl_GameData.Instance.coreSettings.GameVersion;
        DrawDiagnostic("Game Version Match", positive ? "Yes" : "No", positive ? 1 : 2, $"The game version in the bl_Common.php in your server and the game version in the game data doesn't match, make sure they are the same.");

        if (ULoginSettings.RequiredEmailVerification)
        {
            positive = !diagnosticData.data.smtp_host;
            DrawDiagnostic("SMTP Setup", positive ? "Yes" : "No", positive ? 1 : 2, "Email verification is enabled but SMTP is not setup yet, check the email section and follow the instructions to set it up, otherwise verification emails would fail or endup in spam folders.");
        }

        positive = diagnosticData.data.seclib_exist;
        DrawDiagnostic("PHP Secure Lib Exist", positive ? "Yes" : "No", positive ? 1 : 2, "The phpseclib library is required to use the P2P encryption, make sure you have uploaded the phpseclib folder in the same directory as the other ULogin PHP files.");

        positive = diagnosticData.data.mailer_exist;
        DrawDiagnostic("PHP Mailer Lib Exist", positive ? "Yes" : "No", positive ? 1 : 2, "The PHPMailer library is required to send emails, make sure you have uploaded the PHPMailer folder in the same directory as the other ULogin PHP files.");

        positive = diagnosticData.data.templates_exist;
        DrawDiagnostic("HTML Templates Exist", positive ? "Yes" : "No", positive ? 1 : 2, "The templates folder could not be found, make sure you have uploaded the templates folder in the same directory as the other ULogin PHP files.");

        DrawHorizontalSeparator();
        DrawText("<size=18><b>Recommendations</b></size>");
        Space(20);

        positive = !diagnosticData.data.display_errors;
        DrawDiagnostic("Display Errors", positive ? "No" : "Yes", positive ? 0 : 2, "The PHP Display Errors setting is currently enabled, which will output warnings and errors in the responses. While useful for debugging, it should be disabled in production. To do so, update the setting in bl_Common.php.");

        positive = ULoginSettings.SecretKey != "123456";
        DrawDiagnostic("Default Secret Key", positive ? "No" : "Yes", positive ? 1 : 2, "The Secret Key is still the default one, make sure to change it to a custom one in the LoginDataBasePro > Secret Key and in the bl_Common.php script in your server.");

        positive = ULoginSettings.SecretKey.Length > 8;
        DrawDiagnostic("Secret Key Length", positive ? "Valid" : "Invalid", positive ? 1 : 2, "The Secret Key is too short, make sure it is at least 9 chars long and includes letters, digits, and symbols.");

        DrawHorizontalSeparator();
        DrawText("<size=18><b>Information</b></size>");
        Space(20);

        DrawDiagnostic("PHP Version", diagnosticData.data.php_version, 0);
        DrawDiagnostic("Server OS", diagnosticData.data.server_os, 0);
        DrawDiagnostic("Server Software", diagnosticData.data.server_software, 0);
        DrawDiagnostic("Internet Access", diagnosticData.data.internet_access ? "Yes" : "No", 0);
        DrawDiagnostic("Memory Limit", diagnosticData.data.memory_limit, 0);
        DrawDiagnostic("Max Execution Time", diagnosticData.data.max_execution_time, 0);
        int freeSpace = diagnosticData.data.disk_free_space;
        string freeSpaceText = freeSpace > 0 ? $"{freeSpace} MB" : "Unknown";
        DrawDiagnostic("Free Space", freeSpaceText, 0);
        DrawDiagnostic("mysqli Extension", diagnosticData.data.ext_mysqli ? "Yes" : "No", diagnosticData.data.ext_mysqli ? 0 : 2, "The mysqli extension is not enabled in your server.");
        DrawDiagnostic("openssl Extension", diagnosticData.data.ext_openssl ? "Yes" : "No", diagnosticData.data.ext_openssl ? 0 : 2, "The openssl extension is not enabled in your server.");
        DrawDiagnostic("curl Extension", diagnosticData.data.ext_curl ? "Yes" : "No", diagnosticData.data.ext_curl ? 0 : 2, "The curl extension is not enabled in your server.");
    }

    private bl_LoginProDataBase ULoginSettings => bl_LoginProDataBase.Instance;

    private void DrawDiagnostic(string title, string value, int state, string recommendation = "")
    {
        var r = EditorGUILayout.BeginVertical();
        EditorGUI.DrawRect(r, new Color(0, 0, 0, 0.3f));
        EditorGUILayout.BeginHorizontal();
        {
            Space(20);
            EditorGUILayout.LabelField(title);

            Color c = Color.white;
            if (state == 1) c = Color.green;
            else if (state == 2) c = Color.red;
            GUI.color = c;
            EditorGUILayout.LabelField(value, Style.GetUnityStyle("diag-value", EditorStyles.boldLabel, (ref GUIStyle s) =>
            {
                s.alignment = TextAnchor.MiddleRight;
            }));
            GUI.color = Color.white;
            Space(20);
        }
        EditorGUILayout.EndHorizontal();
        Space(5);
        if (state == 2 && !string.IsNullOrEmpty(recommendation))
        {
            EditorGUILayout.HelpBox(" " + recommendation, MessageType.Warning);
        }

        EditorGUILayout.EndVertical();
        Space(10);
    }

    void FetchDiagnostic()
    {
        var wf = new WWWForm();
        wf.AddField("type", 6);
        wf.AddField("sk", bl_LoginProDataBase.GetAPIToken());

        var url = bl_LoginProDataBase.GetUrl("creator");

        var wb = UnityWebRequest.Post(url, wf);
        var wait = wb.SendWebRequest();
        wait.completed += asyncOperation =>
        {
            if (bl_DataBaseUtils.IsNetworkError(wb))
            {
                Debug.LogError($"Error: {wb.error} Message: {wb.downloadHandler.text}");
                diagnosticError = true;
            }
            else
            {
                if (wb.responseCode == 202)
                {
                    diagnosticData = JsonUtility.FromJson<bl_DataBaseCreator.ServerResponse>(wb.downloadHandler.text);
                    Repaint();
                    // Debug.Log("Diagnostic fetched: " + wb.downloadHandler.text);
                }
                else
                {
                    Debug.LogWarning($"Unexpected response ({wb.responseCode}): {wb.downloadHandler.text} : {url}");
                    diagnosticError = true;
                }
            }
        };
    }

    public struct InstallationForm
    {
        public string name;
        public string email;
        public bool hasHosting;
        public string customHosting;
        public HostingProvider hostingProvider;

        public enum HostingProvider
        {
            Awardspace,
            InterServer,
            Other,
        }
    }
    public InstallationForm installationForm;
    private int instaRequestSend = 0;

    void InstallationServiceDoc()
    {
        DrawText("If you are having troubles or just want to save time setting up the server-side database, we offer the installation service upon requests for a small fee.");
        Space(10);
        EditorGUILayout.BeginVertical("box");
        installationForm.name = EditorGUILayout.TextField("Name", installationForm.name);
        installationForm.email = EditorGUILayout.TextField("Email", installationForm.email);
        installationForm.hasHosting = EditorGUILayout.Toggle("Has Hosting Already?", installationForm.hasHosting);
        installationForm.hostingProvider = (InstallationForm.HostingProvider)EditorGUILayout.EnumPopup("Hosting Provider", installationForm.hostingProvider);
        if (installationForm.hostingProvider == InstallationForm.HostingProvider.Other)
        {
            installationForm.customHosting = EditorGUILayout.TextField("Custom Hosting Provider", installationForm.customHosting);
        }
        Space(10);
        if (instaRequestSend == 0 || instaRequestSend == 1)
        {
            GUI.enabled = !string.IsNullOrEmpty(installationForm.email) && !string.IsNullOrEmpty(installationForm.name) && instaRequestSend == 0;
            if (GUILayout.Button("Request Installation Service"))
            {
                SendInstallationRequest();
            }
        }
        else if (instaRequestSend == 2)
        {
            DrawText("Request sent, we will contact you soon.");
        }
        GUI.enabled = true;
        EditorGUILayout.EndVertical();

        /* if (Buttons.FlowButton("Contact Us"))
         {
             Application.OpenURL("https://www.lovattostudio.com/en/select-support/index.html");
         }*/
    }

    void SendInstallationRequest()
    {
        instaRequestSend = 1;
        EditorCoroutines.StartBackgroundTask(SendIRequest());
        IEnumerator SendIRequest()
        {
            string body = $"The user <b>{installationForm.name}</b> has requested the <b>ULogin Pro installation service </b><br><br><b>-Has Hosting:</b> {installationForm.hasHosting}<br><b>-Hosting Provider:</b> {installationForm.hostingProvider}<br><b>-Custom Hosting:</b> {installationForm.customHosting}<br><b>Time Zone:</b>{TimeZone.CurrentTimeZone.StandardName}";

            var wd = new WWWForm();
            wd.AddField("replyTo", installationForm.email);
            wd.AddField("to", "contact.lovattostudio@gmail.com");
            wd.AddField("subject", $"ULogin Pro Request");
            wd.AddField("body", body);
            wd.AddField("replyToTitle", installationForm.name);

            using (var w = UnityWebRequest.Post("https://www.lovattocloud.com/api/mail/index.php", wd))
            {
                spinner.SetActive(true);
                var wait = w.SendWebRequest();
                while (!wait.isDone)
                    yield return null;

                if (bl_DataBaseUtils.IsNetworkError(w))
                {
                    Debug.LogError($"Error sending form: {w.error}:{w.downloadHandler.text}");
                    yield break;
                }

                if (w.responseCode == 202)
                {
                    Debug.Log("Request Send.");
                    instaRequestSend = 2;
                }
                else
                {
                    Debug.Log(w.downloadHandler.text);
                }
                spinner.SetActive(false);
            }
        }
    }

    string checkLog = "";

    private void SelectLocalServerFiles()
    {
        var files = SelectFilesAndFoldersAtPath("Assets/Addons/ULoginSystemPro/Content/Scripts/Php/", ".meta");
        List<UnityEngine.Object> list = new();

        foreach (var path in files)
        {
            var file = AssetDatabase.LoadAssetAtPath(path, typeof(UnityEngine.Object));
            list.Add(file);
        }

        if (list.Count > 0)
        {
            Selection.objects = list.ToArray();
            EditorGUIUtility.PingObject(list[0]);
            EditorApplication.ExecuteMenuItem("Assets/Show in Explorer");
        }
    }

    private string[] SelectFilesAndFoldersAtPath(string folderPath, string extensionToSkip = "")
    {
        try
        {
            List<string> finalResult = new();
            // Get directories
            string[] directories = Directory.GetDirectories(folderPath, "*", SearchOption.TopDirectoryOnly);
            finalResult.AddRange(directories);
            // Get files
            string[] files;
            if (!string.IsNullOrEmpty(extensionToSkip))
            {
                files = Directory.GetFiles(folderPath, "*.*", SearchOption.TopDirectoryOnly)
                                 .Where(file => Path.GetExtension(file) != extensionToSkip).ToArray();
            }
            else
            {
                files = Directory.GetFiles(folderPath, "*.*", SearchOption.TopDirectoryOnly);
            }
            finalResult.AddRange(files);
            return finalResult.ToArray();
        }
        catch (Exception ex)
        {
            Console.WriteLine("An error occurred: " + ex.Message);
            return null;
        }
    }

    public static void CopyFolder(string sourcePath, string destinationPath, bool overwrite = true)
    {
        if (!Directory.Exists(sourcePath))
            throw new DirectoryNotFoundException($"Source directory not found: {sourcePath}");

        Directory.CreateDirectory(destinationPath);

        foreach (string filePath in Directory.GetFiles(sourcePath))
        {
            string destFile = Path.Combine(destinationPath, Path.GetFileName(filePath));
            File.Copy(filePath, destFile, overwrite);
        }

        foreach (string dirPath in Directory.GetDirectories(sourcePath))
        {
            string destDir = Path.Combine(destinationPath, Path.GetFileName(dirPath));
            CopyFolder(dirPath, destDir, overwrite);
        }
    }

    public static void ShowInFileBrowser(string path)
    {
        if (string.IsNullOrEmpty(path))
        {
            Debug.LogWarning("Path is null or empty.");
            return;
        }

        path = Path.GetFullPath(path);

        if (!Directory.Exists(path) && !File.Exists(path))
        {
            Debug.LogWarning($"Path does not exist: {path}");
            return;
        }

#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN
        Process.Start("explorer.exe", $"/select,\"{path}\"");

#elif UNITY_EDITOR_OSX || UNITY_STANDALONE_OSX
        Process.Start("open", $"-R \"{path}\"");

#elif UNITY_EDITOR_LINUX || UNITY_STANDALONE_LINUX
        Process.Start("xdg-open", $"\"{Path.GetDirectoryName(path)}\"");

#else
        Debug.LogWarning("ShowInFileBrowser is not supported on this platform.");
#endif
    }

    [MenuItem("MFPS/Addons/ULogin/Documentation")]
    private static void ShowWindow()
    {
        EditorWindow.GetWindow(typeof(ULoginDocumentation));
    }

    [MenuItem("MFPS/Tutorials/Login/ULogin Pro")]
    private static void ShowWindowMFPS()
    {
        EditorWindow.GetWindow(typeof(ULoginDocumentation));
    }
}