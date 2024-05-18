import React, { useState, useEffect } from 'react';
import { getDocument } from '@api';
import { useParams, useNavigate } from 'react-router-dom';

const DetailsTable = ({ documentData }) => {

    return (
        <table className="details-table">
            <tbody>
                {/* documentProperties section */}
                <tr>
                    <th colSpan="2">documentProperties</th>
                </tr>
                {Object.entries(documentData.documentProperties).map(([key, value]) => (
                    <tr key={key}>
                        <td>{key}</td>
                        <td>{value}</td>
                    </tr>
                ))}
                {/* documentRelations section */}
                {documentData.documentRelations && documentData.documentRelations.length > 0 && (
                    <tr>
                        <th colSpan="2">documentRelations</th>
                    </tr>
                )}
                {documentData.documentRelations && documentData.documentRelations.map((relation, index) => (
                    <React.Fragment key={index}>
                        {/* ChildEdgesProperties */}
                        {relation.ChildEdgesProperties && relation.ChildEdgesProperties.length > 0 && (
                            <>
                                <tr>
                                    <th colSpan="2">Child Edges</th>
                                </tr>
                                {relation.ChildEdgesProperties.map((edge, edgeIndex) => (
                                    <tr key={edgeIndex}>
                                        <td>
                                            <div>Label: {edge.label}</div>
                                            <div>ID: {edge.id}</div>
                                            <div>Name: {edge.name}</div>
                                        </td>
                                    </tr>
                                ))}
                            </>
                        )}
                        {/* ParentEdgesProperties */}
                        {relation.ParentEdgesProperties && relation.ParentEdgesProperties.length > 0 && (
                            <>
                                <tr>
                                    <th colSpan="2">Parent Edges</th>
                                </tr>
                                {relation.ParentEdgesProperties.map((edge, edgeIndex) => (
                                    <tr key={edgeIndex}>
                                        <td>
                                            <div>Label: {edge.label}</div>
                                            <div>ID: {edge.id}</div>
                                            <div>Name: {edge.name}</div>
                                        </td>
                                    </tr>
                                ))}
                            </>
                        )}
                    </React.Fragment>
                ))}
            </tbody>
        </table>
    );
};

export default DetailsTable;
