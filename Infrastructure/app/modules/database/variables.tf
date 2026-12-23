/*
variable "region" {
  type = string
}

variable "project_name" {
  type = string
}

variable "environment" {
  type = string
}

variable "access_key" {
  type = string
}

variable "secret_key" {
  type = string
}
*/



variable "db_identifier" {
  type = string
}

variable "snapshot_identifier" {
  type = string
}

variable "automatedbackup_retention_period" {
  type = number
}

variable "ondel_delete_backup" {
  type = bool
}
variable "ondel_skip_finalsnapshot" {
  type = bool
}
variable "final_snapshot_identifier" {
  type = string
}

variable "allocated_storage" {
  type = number
}

variable "storage_type" {
  type = string
}

variable "storage_encrypted" {
  type = bool
}

variable "subnetgroup_name" {
  type = string
}

variable "security_group_id" {
  type = string
}

variable "db_password" {
  type      = string
  sensitive = true
}

variable "db_username" {
  type = string
}

variable "db_engine" {
  type = string
}

variable "db_version" {
  type = string
}

variable "db_inst_class" {
  type = string
}

variable "publicity" {
  type = bool
}

variable "multi_az" {
  type = bool
}

