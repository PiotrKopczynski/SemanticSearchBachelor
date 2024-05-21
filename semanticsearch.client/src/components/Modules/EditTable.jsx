import React, { useState } from 'react';
import PropTypes from 'prop-types';
import { removeEdge } from '@api';
import { useMsal } from "@azure/msal-react";

const EditTable = ({ documentData, onDelete }) => {
    const [isDeleting, setIsDeleting] = useState(false);
    const { accounts, instance } = useMsal();

    const handleDeleteClick = async (fromLabel, fromId, toLabel, toId) => {
        setIsDeleting(true);
        await removeEdge(fromLabel, fromId, toLabel, toId, accounts, instance);
        onDelete();
        setIsDeleting(false);
    };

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
                                    <React.Fragment key={edgeIndex}>
                                        <tr>
                                            <td>
                                                <div>Label: {edge.label}</div>
                                                <div>ID: {edge.id}</div>
                                                <div>Name: {edge.name}</div>
                                            </td>
                                            <td>
                                                <button
                                                    className="btn btn-danger"
                                                    onClick={() => handleDeleteClick(edge.label, edge.id, "document", documentData.documentProperties.id)}
                                                    disabled={isDeleting}
                                                >
                                                    Delete
                                                </button>
                                            </td>
                                        </tr>
                                    </React.Fragment>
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
                                    <React.Fragment key={edgeIndex}>
                                        <tr>
                                            <td>
                                                <div>Label: {edge.label}</div>
                                                <div>ID: {edge.id}</div>
                                                <div>Name: {edge.name}</div>
                                            </td>
                                            <td>
                                                <button
                                                    className="btn btn-danger"
                                                    onClick={() => handleDeleteClick(edge.label, edge.id, "document", documentData.documentProperties.id)}
                                                    disabled={isDeleting}
                                                >
                                                    {isDeleting ? 'Deleting...' : 'Delete'}
                                                </button>
                                            </td>
                                        </tr>
                                    </React.Fragment>
                                ))}
                            </>
                        )}
                    </React.Fragment>
                ))}
            </tbody>
        </table>
    );
};

// Prop Types validation
EditTable.propTypes = {
    documentData: PropTypes.shape({
        documentProperties: PropTypes.object.isRequired,
        documentRelations: PropTypes.arrayOf(
            PropTypes.shape({
                ChildEdgesProperties: PropTypes.arrayOf(
                    PropTypes.shape({
                        label: PropTypes.string.isRequired,
                        id: PropTypes.string.isRequired,
                        name: PropTypes.string.isRequired,
                    })
                ),
                ParentEdgesProperties: PropTypes.arrayOf(
                    PropTypes.shape({
                        label: PropTypes.string.isRequired,
                        id: PropTypes.string.isRequired,
                        name: PropTypes.string.isRequired,
                    })
                ),
            })
        ),
    }).isRequired,
    onDelete: PropTypes.func.isRequired,
};

export default EditTable;
