import { PublicClientApplication, LogLevel } from "@azure/msal-browser";

//const tenantId = import.meta.env.VITE_TENANTID;
//const clientId = import.meta.env.VITE_CLIENTID;
const redirectUri = "https://bachelor-group-7-semantic-search.azurewebsites.net/";

const msalConfig = {
    auth: {
        client_id: "5a262339-dc29-4b8f-83e1-6c8d46fc11a0",
        authority: "https://login.microsoftonline.com/" + "f0b1ca3a-5868-4aa4-8399-e498bc46493a",
        redirectUri: redirectUri,
        postLogoutRedirectUri: redirectUri,
    },
    cache: {
        cacheLocation: "sessionStorage",
        storeAuthStateInCookie: false,
    },
    system: { // This logging can be removed if no longer neeeded. This can be useful for debugging.
        loggerOptions: {
            loggerCallback: (level, message, containsPii) => {
                if (containsPii) {
                    return;
                }
                switch (level) {
                    case LogLevel.Error:
                        console.error(message);
                        return;
                    case LogLevel.Info:
                        console.info(message);
                        return;
                    case LogLevel.Verbose:
                        console.debug(message);
                        return;
                    case LogLevel.Warning:
                        console.warn(message);
                        return;
                    default:
                        return;
                }
            },
        },
    },
};

if (window.location.hash.includes("AADB2C90091")) {
    // User cancelled the password reset process
    // Redirect back to the sign-in page immediately
    window.location.href = "/";
}

const msalInstance = new PublicClientApplication(msalConfig);

export default msalInstance;