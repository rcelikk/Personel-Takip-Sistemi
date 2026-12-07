// window.confirm yerine kendi onay penceremiz: Türkçe düğmeler, "localhost says" yazısı yok
type Props = {
    message: string;
    confirmText?: string;
    onConfirm: () => void;
    onCancel: () => void;
};

export default function ConfirmDialog({ message, confirmText = 'Sil', onConfirm, onCancel }: Props) {
    return (
        <div className="modal-overlay" onClick={onCancel}>
            <div className="modal" onClick={(e) => e.stopPropagation()}>
                <p>{message}</p>
                <div className="modal-actions">
                    <button className="btn btn-secondary" onClick={onCancel}>Vazgeç</button>
                    <button className="btn btn-danger-solid" onClick={onConfirm}>{confirmText}</button>
                </div>
            </div>
        </div>
    );
}