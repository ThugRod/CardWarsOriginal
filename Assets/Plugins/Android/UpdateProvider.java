package com.thugboatltd.cardwars;

import android.app.Activity;
import android.content.ContentProvider;
import android.content.ContentValues;
import android.content.Context;
import android.content.Intent;
import android.database.Cursor;
import android.database.MatrixCursor;
import android.net.Uri;
import android.os.Build;
import android.os.ParcelFileDescriptor;
import android.provider.OpenableColumns;
import java.io.File;
import java.io.FileNotFoundException;

/**
 * Hands a downloaded update to Android's own installer, which asks the player to confirm. Used by AppUpdater.cs.
 * Android refuses an APK that is not signed with the same key as the installed game.
 */
public class UpdateProvider extends ContentProvider {
    private static final String TYPE = "application/vnd.android.package-archive";

    public static void install(Activity activity, String path) {
        // The installer of Android 6 and older only reads plain files.
        Uri uri = Build.VERSION.SDK_INT < 24
                ? Uri.fromFile(new File(path))
                : Uri.parse("content://" + activity.getPackageName() + ".update/CardWars.apk");
        Intent intent = new Intent(Intent.ACTION_VIEW);
        intent.setDataAndType(uri, TYPE);
        intent.addFlags(Intent.FLAG_GRANT_READ_URI_PERMISSION | Intent.FLAG_ACTIVITY_NEW_TASK);
        activity.startActivity(intent);
    }

    /** The only file this ever serves, whatever the address says. Unity keeps its cache in one of these two folders. */
    private File update() {
        Context context = getContext();
        File file = new File(context.getExternalCacheDir(), "update/CardWars.apk");
        return file.exists() ? file : new File(context.getCacheDir(), "update/CardWars.apk");
    }

    @Override
    public boolean onCreate() {
        return true;
    }

    @Override
    public String getType(Uri uri) {
        return TYPE;
    }

    @Override
    public ParcelFileDescriptor openFile(Uri uri, String mode) throws FileNotFoundException {
        return ParcelFileDescriptor.open(update(), ParcelFileDescriptor.MODE_READ_ONLY);
    }

    @Override
    public Cursor query(Uri uri, String[] projection, String selection, String[] selectionArgs, String sortOrder) {
        String[] columns = projection != null ? projection : new String[] {OpenableColumns.DISPLAY_NAME, OpenableColumns.SIZE};
        Object[] row = new Object[columns.length];
        for (int i = 0; i < columns.length; i++) {
            if (OpenableColumns.DISPLAY_NAME.equals(columns[i])) {
                row[i] = "CardWars.apk";
            } else if (OpenableColumns.SIZE.equals(columns[i])) {
                row[i] = update().length();
            }
        }
        MatrixCursor cursor = new MatrixCursor(columns, 1);
        cursor.addRow(row);
        return cursor;
    }

    @Override
    public Uri insert(Uri uri, ContentValues values) {
        throw new UnsupportedOperationException();
    }

    @Override
    public int delete(Uri uri, String selection, String[] selectionArgs) {
        throw new UnsupportedOperationException();
    }

    @Override
    public int update(Uri uri, ContentValues values, String selection, String[] selectionArgs) {
        throw new UnsupportedOperationException();
    }
}
