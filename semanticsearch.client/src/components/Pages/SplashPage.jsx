import React, { useState } from 'react';
import NavBar from '@modules/NavBar';
import SearchBar from '@modules/SearchBar';

const SplashPage = () => {

    return (
        <div className="splash-page">
            <NavBar />
            <div style={{ display: 'flex', flexDirection: 'column', alignItems: 'center', justifyContent: 'center', minHeight: '90vh' }}>
                <h1>Semantic Search</h1>
                <h2>Bachelor GR7/15</h2>
                <SearchBar/>
            </div>
        </div>
    );
};

export default SplashPage;
