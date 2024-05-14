import React from 'react';
import { Link } from 'react-router-dom';
import iconImage from '/src/assets/icon.png';
import Login from '@modules/Login';

const NavBar = () => {
    return (
        <nav>
            <ul>
                <Link to="/"><img src={iconImage} alt="Icon" style={{ position: 'relative', width: '32px', height: '32px', marginRight: '20px' }} /></Link>
                <li>
                    <Link to="/">Search</Link>
                </li>
                <li>
                    <Link to="/Upload">Upload</Link>
                </li>
                <li>
                    <Link to="/Properties">Properties</Link>
                </li>
                <li>
                    <Login/>
                </li>
            </ul>
        </nav>
    );
};

export default NavBar;
