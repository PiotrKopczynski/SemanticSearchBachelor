import React, { useState, useEffect } from 'react';
import { useMsal } from "@azure/msal-react";

const Login = () => {
    const { instance, accounts, inProgress } = useMsal();
    const [userName, setUserName] = useState('');

    useEffect(() => {
        if (accounts.length > 0) {
            const givenName = accounts[0].idTokenClaims.given_name;
            const surname = accounts[0].idTokenClaims.family_name;
            setUserName(`${givenName} ${surname}`);
        }
    }, [accounts]);

    const handleLogout = () => {
        if (inProgress === "none") {
            instance.logout();
        }
    };

    function handleSelectChange(event) {
        const selectedOption = event.target.value;

        switch (selectedOption) {
            case "logout":
                handleLogout();
                break;
            case "manageAccount":
                window.location.href = 'https://account.microsoft.com'; // or https://portal.azure.com
                break;
            default:
                // No action
                break;
        }
    }

    if (inProgress !== "none") {
        // The authentication process is in progress
        return <div>Loading...</div>;
    }

    return (
        <div>
            {accounts.length > 0 ? ( // Show different options based on user authentication
                    <>
                        <select className="custom-select" onChange={handleSelectChange}>
                            <option value="">{userName ? `Hello, ${userName}` : 'Select an action'}</option>
                            <option value="logout">Logout</option>
                            <option value="manageAccount">Manage Account</option>
                        </select>
                    </>
                ) : (
                    <li>
                        <button onClick={() => instance.loginRedirect()}>Login</button>
                    </li>
                )}
        </div>
    );
};

export default Login;
