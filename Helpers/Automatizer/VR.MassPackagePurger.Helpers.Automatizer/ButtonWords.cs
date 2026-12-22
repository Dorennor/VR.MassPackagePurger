/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Modified in 2026 by Dorennor for Mass Package Purger (a fork): the word lists of UninstallerAutomatizer's 23
    language files in one place.
*/

namespace VR.MassPackagePurger.Helpers.Automatizer
{
    /// <summary>
    /// Names of uninstaller buttons in every language BCU knows. An uninstaller speaks its own language, so
    /// all of them are always looked for; earlier words win.
    /// </summary>
    internal static class ButtonWords
    {
        /// <summary>
        /// Go on: uninstall, OK, next, yes.
        /// </summary>
        public static readonly string[] Good =
        [
            "uninstall", "ok", "accept", "apply", "close", "yes", "delete", "remove", "clean", "akzeptieren",
            "bestätigen", "schliessen", "ja", "löschen", "entfernen", "säubern", "απεγκατάσταση", "εντάξει",
            "αποδοχή", "κλείσιμο", "ναι", "διαγραφή", "αφαίρεση", "καθαρισμός", "desinstalar", "aceptar", "aplicar",
            "cerrar", "sí", "borrar", "eliminar", "limpiar", "désinstaller", "accepter", "appliquer", "fermer", "oui",
            "supprimer", "enlever", "nettoyer", "eltávolítás", "elfogad", "alkalmaz", "bezárás", "igen", "törlés",
            "tisztítás", "disinstalla", "accetta", "applica", "chiudi", "sì", "cancella", "rimuovi", "pulisci",
            "アンインストール", "제거", "확인", "동의", "적용", "닫기", "예", "삭제", "지우기", "정리", "de-installeer", "accepteer",
            "toepassen", "sluiten", "verwijderen", "opschonen", "odinstaluj", "akceptuj", "zaakceptuj", "dezinstaluj",
            "zamknij", "tak", "zatwierdź", "potwierdź", "usuń", "wyczyść", "aceitar", "fechar", "sim", "excluir",
            "remover", "limpar", "деинсталлировать", "принять", "применить", "закрыть", "да", "удалить", "очистить",
            "odstrani", "vredu", "sprejmi", "uporabi", "zapri", "da", "izbriši", "počisti", "avinstallera",
            "acceptera", "tillämpa", "stäng", "radera", "ta bort", "rensa", "kaldırma", "tamam", "onayla", "uygula",
            "evet", "sil", "kaldır", "temizle", "видалити", "ок", "прийняти", "застосувати", "закрити", "так",
            "вилучити", "очистити", "gỡ cài đặt", "đồng ý", "chấp nhận", "áp dụng", "đóng", "có", "xóa", "gỡ bỏ",
            "dọn dẹp", "卸载", "确定", "接受", "应用", "关闭", "是", "删除", "移除", "清理", "確定", "套用", "關閉", "刪除",
        ];

        /// <summary>
        /// Leave or go back; never pressed.
        /// </summary>
        public static readonly string[] Cancel =
        [
            "cancel", "abort", "back", "wiederrufen", "abbruch", "zurück", "άκυρο", "διακοπή", "πίσω", "cancelar",
            "abortar", "retroceder", "annuler", "abandonner", "arrière", "mégse", "megszakítás", "vissza", "annulla",
            "abbandona", "indietro", "キャンセル", "취소", "중단", "뒤로", "annuleren", "afbreken", "terug", "anuluj", "wróć",
            "wstecz", "voltar", "выход", "отмена", "назад", "prekliči", "prekini", "nazaj", "avbryt", "ångra",
            "tillbaka", "İptal", "vazgeç", "geri", "скасувати", "перервати", "huỷ", "huỷ bỏ", "quay lại", "取消", "中断",
            "返回", "中斷",
        ];

        /// <summary>
        /// Refuse; pressed only when it is the single button left.
        /// </summary>
        public static readonly string[] Bad =
        [
            "no", "decline", "nein", "ablehnen", "όχι", "απόρριψη", "rechazar", "non", "décliner", "nem",
            "elutasítás", "rifiuta", "拒否", "아니오", "거절", "nee", "afwijzen", "nie", "odmawiam", "odmów", "não",
            "recusar", "нет", "отклонить", "ne", "zavrni", "nej", "avböj", "hayır", "reddet", "ні", "відхилити",
            "không", "từ chối", "否", "拒绝", "拒絕",
        ];
    }
}
