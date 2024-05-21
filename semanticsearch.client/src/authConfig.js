import { PublicClientApplication, LogLevel } from "@azure/msal-browser";

const tenantId = import.meta.env.VITE_TENANTID;
const clientId = import.meta.env.VITE_CLIENTID;
const redirectUri = import.meta.env.VITE_REDIRECTURI;

const msalConfig = {
    auth: {
        client_id: clientId,
        authority: "https://login.microsoftonline.com/" + tenantId,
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