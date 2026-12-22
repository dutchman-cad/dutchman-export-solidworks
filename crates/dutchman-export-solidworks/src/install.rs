//! `install-addin`: Dutchman calls this on every exporter module. There is no SolidWorks add-in to
//! install yet, so it says so.

use std::path::{Path, PathBuf};

pub fn install_addin(_app_dir: Option<&Path>) -> Result<PathBuf, String> {
    Err(
        "the SolidWorks add-in is not made yet; use dutchman-export-solidworks-batch.exe for now."
            .to_string(),
    )
}
