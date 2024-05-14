import { PublicClientApplication, LogLevel } from "@azure/msal-browser";

const msalConfig = {
    auth: {
        clientId: import.meta.env.VITE_CLIENTID,
        authority: "https://login.microsoftonline.com/" + import.meta.env.VITE_TENANTID,
        redirectUri: 'https://localhost:5173',
        postLogoutRedirectUri: 'https://localhost:5173',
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