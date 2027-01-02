
resource "aws_db_instance" "rds_instance" {

  identifier          = "${var.prefix}-${var.db_identifier}"
  snapshot_identifier = var.snapshot_identifier

  allocated_storage = var.allocated_storage
  storage_type      = var.storage_type
  storage_encrypted = var.storage_encrypted
  #kms_key_id                  = data.aws_kms_key.by_id.arn # will use default RDS KMS key 


  backup_retention_period   = var.automatedbackup_retention_period
  delete_automated_backups  = var.ondel_delete_backup
  skip_final_snapshot       = var.ondel_skip_finalsnapshot
  final_snapshot_identifier = "${var.prefix}-${var.db_identifier}-final"


  db_subnet_group_name   = var.subnetgroup_name
  vpc_security_group_ids = [var.security_group_id]
  publicly_accessible    = var.publicity


  engine                     = var.db_engine
  engine_version             = var.db_version
  instance_class             = var.db_inst_class
  auto_minor_version_upgrade = true


  multi_az = var.multi_az #Free tier not support multi-az
  password = var.db_password
  username = var.db_username



  timeouts {
    create = "3h"
    delete = "3h"
    update = "3h"
  }
}

